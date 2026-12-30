use std::collections::HashMap;
use std::collections::hash_map::Entry;
use std::fs::File;
use std::io;
use std::os::fd::FromRawFd;
use std::os::unix::fs::FileExt;
use std::os::unix::process::CommandExt;
use std::process::Command;
use std::time::{Duration, Instant};

use libc::pid_t;

use crate::dotnet::Launch;
use crate::policy::{self, Decision, Policy, Tracee};
use crate::sys::{self, SyscallStop};

const RUNTIME_OVERHEAD_MB: u64 = 64;
const TICK: Duration = Duration::from_millis(20);
const OUTPUT_HEAD: usize = 2048;

pub struct Limits {
    pub cpu_seconds: u64,
    pub wall: Duration,
    pub memory_mb: u64,
    pub output_kb: u64,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Verdict {
    Ok,
    RuntimeError,
    SecurityViolation,
    TimeLimit,
    OutputLimit,
    MemoryLimit,
}

pub struct Report {
    pub verdict: Verdict,
    pub detail: String,
    pub exit_code: i32,
    pub signal: i32,
    pub cpu: Duration,
    pub wall: Duration,
    pub max_rss_kb: i64,
    pub syscalls: u64,
    pub stdout: String,
    pub stderr: String,
}

pub fn run(launch: &Launch, limits: &Limits, policy: &Policy, stdin: File, trace: bool) -> io::Result<Report> {
    let stdout = memfd(c"minijail-stdout")?;
    let stderr = memfd(c"minijail-stderr")?;

    let started = Instant::now();
    let pid = spawn(launch, limits, stdin, &stdout, &stderr)?;
    let mut supervisor = Supervisor {
        pid,
        policy,
        limits,
        trace,
        deadline: started + limits.wall,
        threads: HashMap::from([(pid, Thread::default())]),
        opening: None,
        deferred: Vec::new(),
        syscalls: 0,
        out_of_memory: false,
        out_of_threads: false,
        verdict: None,
    };
    let end = supervisor.supervise().inspect_err(|_| kill_and_wait(pid))?;
    let wall = started.elapsed();

    let stderr = read_head(&stderr)?;
    let (verdict, detail) = supervisor.judge(&end, &stderr);
    Ok(Report {
        verdict,
        detail,
        exit_code: end.exit_code,
        signal: end.signal,
        cpu: end.cpu,
        wall,
        max_rss_kb: end.max_rss_kb,
        syscalls: supervisor.syscalls,
        stdout: read_head(&stdout)?,
        stderr,
    })
}

fn spawn(launch: &Launch, limits: &Limits, stdin: File, stdout: &File, stderr: &File) -> io::Result<pid_t> {
    let rlimits = [
        (libc::RLIMIT_CPU, limits.cpu_seconds, limits.cpu_seconds + 1),
        (libc::RLIMIT_DATA, (limits.memory_mb + RUNTIME_OVERHEAD_MB) << 20, (limits.memory_mb + RUNTIME_OVERHEAD_MB) << 20),
        (libc::RLIMIT_FSIZE, limits.output_kb << 10, limits.output_kb << 10),
        (libc::RLIMIT_NOFILE, 256, 256),
        (libc::RLIMIT_CORE, 0, 0),
    ];

    let mut command = Command::new(&launch.exe);
    command
        .args(&launch.args)
        .env_clear()
        .envs(launch.env.iter().map(|(k, v)| (k, v)))
        .stdin(stdin)
        .stdout(stdout.try_clone()?)
        .stderr(stderr.try_clone()?);

    unsafe {
        command.pre_exec(move || {
            for (resource, soft, hard) in rlimits {
                set_rlimit(resource, soft, hard)?;
            }
            check(libc::prctl(libc::PR_SET_NO_NEW_PRIVS, 1, 0, 0, 0))?;
            close_inherited_fds_on_exec();
            check(libc::ptrace(libc::PTRACE_TRACEME, 0, 0, 0) as i32)
        });
    }
    let pid = command.spawn()?.id() as pid_t;

    let mut status = 0;
    check(unsafe { libc::waitpid(pid, &mut status, libc::__WALL) })?;
    if !libc::WIFSTOPPED(status) {
        return Err(io::Error::other(format!("program zginął przy starcie (status 0x{status:x})")));
    }
    sys::set_options(
        pid,
        libc::PTRACE_O_TRACESYSGOOD
            | libc::PTRACE_O_EXITKILL
            | libc::PTRACE_O_TRACECLONE
            | libc::PTRACE_O_TRACEFORK
            | libc::PTRACE_O_TRACEVFORK
            | libc::PTRACE_O_TRACEEXEC,
    )
    .and_then(|()| sys::resume(pid, 0))
    .inspect_err(|_| kill_and_wait(pid))?;
    Ok(pid)
}

#[derive(Default)]
struct Thread {
    on_exit: OnExit,
    nr: u64,
}

#[derive(Default, Clone, Copy, PartialEq, Eq)]
enum OnExit {
    #[default]
    Nothing,
    VerifyFd { writes: bool },
    ReturnError(i32),
}

struct End {
    exit_code: i32,
    signal: i32,
    cpu: Duration,
    max_rss_kb: i64,
}

struct Supervisor<'a> {
    pid: pid_t,
    policy: &'a Policy,
    limits: &'a Limits,
    trace: bool,
    deadline: Instant,
    threads: HashMap<pid_t, Thread>,
    opening: Option<pid_t>,
    deferred: Vec<pid_t>,
    syscalls: u64,
    out_of_memory: bool,
    out_of_threads: bool,
    verdict: Option<(Verdict, String)>,
}

impl Supervisor<'_> {
    fn supervise(&mut self) -> io::Result<End> {
        let _ticker = Ticker::start()?;
        loop {
            if self.verdict.is_none() && Instant::now() >= self.deadline {
                let limit = self.limits.wall.as_millis();
                self.stop(Verdict::TimeLimit, format!("przekroczono limit czasu ściennego ({limit} ms)"));
            }

            let mut status = 0;
            let mut usage: libc::rusage = unsafe { std::mem::zeroed() };
            let tid = unsafe { libc::wait4(-1, &mut status, libc::__WALL, &mut usage) };
            if tid < 0 {
                match io::Error::last_os_error() {
                    e if e.kind() == io::ErrorKind::Interrupted => continue,
                    e => return Err(e),
                }
            }

            if libc::WIFSTOPPED(status) {
                match self.on_stop(tid, status) {
                    Err(e) if e.raw_os_error() != Some(libc::ESRCH) => return Err(e),
                    _ => continue,
                }
            }

            self.threads.remove(&tid);
            if self.opening == Some(tid) {
                self.finish_open()?;
            }
            if tid == self.pid {
                let exited = libc::WIFEXITED(status);
                return Ok(End {
                    exit_code: if exited { libc::WEXITSTATUS(status) } else { 0 },
                    signal: if exited { 0 } else { libc::WTERMSIG(status) },
                    cpu: to_duration(usage.ru_utime) + to_duration(usage.ru_stime),
                    max_rss_kb: usage.ru_maxrss as i64,
                });
            }
        }
    }

    fn on_stop(&mut self, tid: pid_t, status: i32) -> io::Result<()> {
        let signal = libc::WSTOPSIG(status);
        let event = status >> 16;

        if signal == libc::SIGTRAP | 0x80 {
            return self.on_syscall_stop(tid);
        }
        if event != 0 {
            if event != libc::PTRACE_EVENT_CLONE {
                self.stop(Verdict::SecurityViolation, "próba utworzenia nowego procesu".into());
            }
            return sys::resume(tid, 0);
        }
        if let Entry::Vacant(new_thread) = self.threads.entry(tid) {
            new_thread.insert(Thread::default());
            return sys::resume(tid, 0);
        }
        match signal {
            libc::SIGXCPU => self.stop(Verdict::TimeLimit, self.cpu_limit_exceeded()),
            libc::SIGXFSZ => {
                self.stop(Verdict::OutputLimit, format!("przekroczono limit wyjścia ({} KB)", self.limits.output_kb));
            }
            libc::SIGSTOP | libc::SIGTSTP | libc::SIGTTIN | libc::SIGTTOU => return sys::resume(tid, 0),
            _ => return sys::resume(tid, signal),
        }
        Ok(())
    }

    fn on_syscall_stop(&mut self, tid: pid_t) -> io::Result<()> {
        if self.verdict.is_some() {
            return Ok(());
        }
        match sys::syscall_stop(tid)? {
            SyscallStop::Entry { .. } if self.opening.is_some() => {
                self.deferred.push(tid);
                Ok(())
            }
            SyscallStop::Entry { arch, nr, args } => self.on_entry(tid, arch, nr, &args),
            SyscallStop::Exit { ret } => self.on_exit(tid, ret),
            SyscallStop::Other => sys::resume(tid, 0),
        }
    }

    fn on_entry(&mut self, tid: pid_t, arch: u32, nr: u64, args: &[u64; 6]) -> io::Result<()> {
        self.syscalls += 1;
        let tracee = Tracee {
            pid: self.pid,
            tid,
            threads: &|t| self.threads.contains_key(&t),
            thread_count: self.threads.len(),
        };
        let decision = self.policy.check(&tracee, arch, nr, args);
        if self.trace {
            let outcome = match &decision {
                Decision::Allow | Decision::AllowThenVerifyFd { .. } => "ALLOW".into(),
                Decision::Refuse(errno) => format!("REFUSE: errno {errno}"),
                Decision::Kill(reason) => format!("DENY: {reason}"),
            };
            eprintln!("  [{tid}] {:<16}({:x}, {:x}, {:x})  {outcome}", policy::name_of(nr), args[0], args[1], args[2]);
        }

        let on_exit = match decision {
            Decision::Allow => OnExit::Nothing,
            Decision::AllowThenVerifyFd { writes } => {
                self.opening = Some(tid);
                OnExit::VerifyFd { writes }
            }
            Decision::Refuse(errno) => {
                sys::skip_syscall(tid)?;
                self.out_of_threads |= nr as libc::c_long == libc::SYS_clone;
                OnExit::ReturnError(errno)
            }
            Decision::Kill(reason) => {
                self.stop(Verdict::SecurityViolation, reason);
                return Ok(());
            }
        };
        self.threads.insert(tid, Thread { on_exit, nr });
        sys::resume(tid, 0)
    }

    fn on_exit(&mut self, tid: pid_t, ret: i64) -> io::Result<()> {
        let thread = self.threads.entry(tid).or_default();
        let nr = thread.nr as libc::c_long;
        match std::mem::take(&mut thread.on_exit) {
            OnExit::Nothing => {
                let allocates = [libc::SYS_mmap, libc::SYS_mprotect, libc::SYS_mremap].contains(&nr);
                self.out_of_memory |= allocates && ret == -i64::from(libc::ENOMEM);
            }
            OnExit::ReturnError(errno) => sys::set_return(tid, -i64::from(errno))?,
            OnExit::VerifyFd { writes } => {
                if ret >= 0
                    && let Err(reason) = self.policy.verify_opened_fd(self.pid, ret, writes)
                {
                    self.stop(Verdict::SecurityViolation, reason);
                    return Ok(());
                }
                self.finish_open()?;
            }
        }
        sys::resume(tid, 0)
    }

    fn finish_open(&mut self) -> io::Result<()> {
        self.opening = None;
        for tid in std::mem::take(&mut self.deferred) {
            match self.on_syscall_stop(tid) {
                Err(e) if e.raw_os_error() != Some(libc::ESRCH) => return Err(e),
                _ => {}
            }
        }
        Ok(())
    }

    fn stop(&mut self, verdict: Verdict, reason: String) {
        self.verdict.get_or_insert((verdict, reason));
        kill(self.pid);
    }

    fn cpu_limit_exceeded(&self) -> String {
        format!("przekroczono limit czasu CPU ({} s)", self.limits.cpu_seconds)
    }

    fn judge(&mut self, end: &End, stderr: &str) -> (Verdict, String) {
        if let Some(verdict) = self.verdict.take() {
            return verdict;
        }
        if end.signal == libc::SIGKILL {
            return if end.cpu >= Duration::from_secs(self.limits.cpu_seconds) {
                (Verdict::TimeLimit, self.cpu_limit_exceeded())
            } else {
                (Verdict::RuntimeError, "program zabity z zewnątrz (np. OOM killer kontenera)".into())
            };
        }
        if end.signal == 0 && end.exit_code == 0 {
            return (Verdict::Ok, String::new());
        }
        if self.out_of_threads {
            return (Verdict::RuntimeError, format!("przekroczono limit wątków ({})", policy::MAX_THREADS));
        }
        if self.out_of_memory || stderr.contains("Out of memory") || stderr.contains("OutOfMemoryException") {
            return (Verdict::MemoryLimit, format!("przekroczono limit pamięci ({} MB)", self.limits.memory_mb));
        }
        let detail = match end.signal {
            0 => format!("kod wyjścia {}", end.exit_code),
            libc::SIGABRT => "program przerwany (SIGABRT — nieobsłużony wyjątek lub przepełnienie stosu)".into(),
            libc::SIGSEGV => "program zabity sygnałem 11 (SIGSEGV — błąd pamięci)".into(),
            signal => format!("program zabity sygnałem {signal}"),
        };
        (Verdict::RuntimeError, detail)
    }
}

struct Ticker;

impl Ticker {
    fn start() -> io::Result<Self> {
        extern "C" fn ignore(_: i32) {}
        let mut action: libc::sigaction = unsafe { std::mem::zeroed() };
        action.sa_sigaction = ignore as extern "C" fn(i32) as usize;
        check(unsafe { libc::sigaction(libc::SIGALRM, &action, std::ptr::null_mut()) })?;
        check(unsafe {
            let mut alarm: libc::sigset_t = std::mem::zeroed();
            libc::sigemptyset(&mut alarm);
            libc::sigaddset(&mut alarm, libc::SIGALRM);
            libc::sigprocmask(libc::SIG_UNBLOCK, &alarm, std::ptr::null_mut())
        })?;
        Self::set(TICK)?;
        Ok(Ticker)
    }

    fn set(period: Duration) -> io::Result<()> {
        let tick = libc::timeval { tv_sec: 0, tv_usec: period.as_micros() as _ };
        let timer = libc::itimerval { it_interval: tick, it_value: tick };
        check(unsafe { libc::setitimer(libc::ITIMER_REAL, &timer, std::ptr::null_mut()) })
    }
}

impl Drop for Ticker {
    fn drop(&mut self) {
        let _ = Self::set(Duration::ZERO);
    }
}

fn check(ret: i32) -> io::Result<()> {
    if ret < 0 { Err(io::Error::last_os_error()) } else { Ok(()) }
}

fn kill(pid: pid_t) {
    unsafe { libc::kill(pid, libc::SIGKILL) };
}

fn kill_and_wait(pid: pid_t) {
    kill(pid);
    loop {
        let mut status = 0;
        let tid = unsafe { libc::waitpid(-1, &mut status, libc::__WALL) };
        if tid < 0 && io::Error::last_os_error().kind() == io::ErrorKind::Interrupted {
            continue;
        }
        if tid < 0 || tid == pid && !libc::WIFSTOPPED(status) {
            return;
        }
    }
}

fn set_rlimit(resource: i32, soft: u64, hard: u64) -> io::Result<()> {
    let mut limit = libc::rlimit { rlim_cur: 0, rlim_max: 0 };
    check(unsafe { libc::getrlimit(resource as _, &mut limit) })?;
    limit.rlim_max = limit.rlim_max.min(hard);
    limit.rlim_cur = limit.rlim_max.min(soft);
    check(unsafe { libc::setrlimit(resource as _, &limit) })
}

fn close_inherited_fds_on_exec() {
    const CLOSE_RANGE_CLOEXEC: u32 = 4;
    let done = unsafe { libc::syscall(libc::SYS_close_range, 3u32, u32::MAX, CLOSE_RANGE_CLOEXEC) } == 0;
    if !done {
        for fd in 3..4096 {
            unsafe { libc::fcntl(fd, libc::F_SETFD, libc::FD_CLOEXEC) };
        }
    }
}

fn memfd(name: &std::ffi::CStr) -> io::Result<File> {
    let fd = unsafe { libc::memfd_create(name.as_ptr(), libc::MFD_CLOEXEC) };
    check(fd)?;
    Ok(unsafe { File::from_raw_fd(fd) })
}

fn read_head(file: &File) -> io::Result<String> {
    let mut buffer = [0; OUTPUT_HEAD];
    let n = file.read_at(&mut buffer, 0)?;
    let mut text = String::from_utf8_lossy(&buffer[..n]).into_owned();
    let total = file.metadata()?.len();
    if total > n as u64 {
        text.push_str(&format!("\n… (ucięto, razem {total} B)"));
    }
    Ok(text)
}

fn to_duration(t: libc::timeval) -> Duration {
    Duration::new(t.tv_sec as u64, t.tv_usec as u32 * 1000)
}
