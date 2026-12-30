
use std::cell::Cell;
use std::collections::BTreeSet;
use std::ffi::OsStr;
use std::fs;
use std::io;
use std::os::unix::ffi::OsStrExt;
use std::path::{Path, PathBuf};

use libc::{c_long, pid_t};

use crate::sys;

pub const MAX_THREADS: usize = 128;

const MAX_SHARED_MEMORY: u64 = 16 << 20;

const SYSTEM_READABLE: &[&str] = &[
    "/lib",
    "/lib64",
    "/usr/lib",
    "/usr/lib64",
    "/usr/share/zoneinfo",
    "/usr/share/icu",
    "/etc/ld.so.cache",
    "/etc/localtime",
    "/etc/timezone",
    "/proc/meminfo",
    "/proc/cpuinfo",
    "/proc/stat",
    "/proc/filesystems",
    "/proc/sys/vm/overcommit_memory",
    "/proc/sys/vm/max_map_count",
    "/sys/fs/cgroup",
    "/sys/devices/system/cpu",
    "/sys/devices/system/node",
    "/dev/null",
    "/dev/zero",
    "/dev/random",
    "/dev/urandom",
];

const PROC_SELF_READABLE: &[&str] =
    &["maps", "stat", "statm", "status", "mountinfo", "cgroup", "cmdline", "auxv", "limits", "task"];
const PROC_THREAD_READABLE: &[&str] = &["stat", "status", "comm"];

pub enum Decision {
    Allow,
    AllowThenVerifyFd { writes: bool },
    Refuse(i32),
    Kill(String),
}

pub struct Tracee<'a> {
    pub pid: pid_t,
    pub tid: pid_t,
    pub threads: &'a dyn Fn(pid_t) -> bool,
    pub thread_count: usize,
}

pub struct Policy {
    readable: BTreeSet<PathBuf>,
    writable: BTreeSet<PathBuf>,
    shared_memory: Cell<u64>,
}

impl Policy {
    pub fn new(extra: Vec<PathBuf>, writable: Vec<PathBuf>) -> Self {
        let system = SYSTEM_READABLE.iter().map(PathBuf::from);
        let readable =
            system.chain(extra).chain(writable.iter().cloned()).filter_map(|p| fs::canonicalize(p).ok()).collect();
        Policy { readable, writable: writable.into_iter().collect(), shared_memory: Cell::new(0) }
    }

    pub fn check(&self, t: &Tracee, arch: u32, nr: u64, a: &[u64; 6]) -> Decision {
        if arch != sys::AUDIT_ARCH {
            return Decision::Kill(format!("nieoczekiwana architektura syscalli (0x{arch:x})"));
        }

        match nr as c_long {
            libc::SYS_munmap | libc::SYS_mprotect | libc::SYS_mremap | libc::SYS_brk
            | libc::SYS_madvise | libc::SYS_msync | libc::SYS_membarrier | libc::SYS_get_mempolicy => Decision::Allow,

            libc::SYS_futex | libc::SYS_set_robust_list | libc::SYS_set_tid_address | libc::SYS_rseq
            | libc::SYS_sched_yield | libc::SYS_sched_getaffinity | libc::SYS_rt_sigaction
            | libc::SYS_rt_sigprocmask | libc::SYS_rt_sigreturn | libc::SYS_sigaltstack
            | libc::SYS_restart_syscall | libc::SYS_exit | libc::SYS_exit_group => Decision::Allow,

            libc::SYS_sched_getscheduler | libc::SYS_sched_getparam | libc::SYS_sched_get_priority_max
            | libc::SYS_sched_get_priority_min => Decision::Allow,
            libc::SYS_sched_setaffinity | libc::SYS_sched_setscheduler => check_sched(t, nr, a),

            libc::SYS_read | libc::SYS_readv | libc::SYS_pread64 | libc::SYS_preadv
            | libc::SYS_lseek | libc::SYS_close | libc::SYS_dup | libc::SYS_dup3
            | libc::SYS_fstat | libc::SYS_newfstatat | libc::SYS_statx | libc::SYS_statfs
            | libc::SYS_fstatfs | libc::SYS_readlinkat | libc::SYS_faccessat | libc::SYS_faccessat2
            | libc::SYS_getdents64 | libc::SYS_getcwd | libc::SYS_fadvise64 | libc::SYS_flock
            | libc::SYS_pipe2 | libc::SYS_ppoll => Decision::Allow,

            libc::SYS_getpid | libc::SYS_gettid | libc::SYS_getppid | libc::SYS_getsid | libc::SYS_getuid
            | libc::SYS_geteuid | libc::SYS_getgid | libc::SYS_getegid | libc::SYS_uname
            | libc::SYS_sysinfo | libc::SYS_getrusage | libc::SYS_getrandom
            | libc::SYS_clock_gettime | libc::SYS_clock_getres | libc::SYS_clock_nanosleep
            | libc::SYS_nanosleep | libc::SYS_gettimeofday => Decision::Allow,

            #[cfg(target_arch = "x86_64")]
            libc::SYS_arch_prctl | libc::SYS_access | libc::SYS_stat | libc::SYS_lstat
            | libc::SYS_readlink | libc::SYS_pipe | libc::SYS_poll | libc::SYS_dup2
            | libc::SYS_time | libc::SYS_getrlimit => Decision::Allow,

            libc::SYS_mmap => self.check_mmap(a),
            libc::SYS_clone => check_clone(t, a[0]),
            libc::SYS_clone3 => Decision::Refuse(libc::ENOSYS),

            libc::SYS_write | libc::SYS_writev | libc::SYS_pwrite64 | libc::SYS_pwritev => {
                if self.is_writable_fd(t, a[0]) { Decision::Allow } else { check_write(t, nr, a[0]) }
            }
            libc::SYS_ftruncate if self.is_writable_fd(t, a[0]) => Decision::Allow,
            libc::SYS_openat => self.check_open(t, a[0] as i32, a[1], a[2] as i32),
            #[cfg(target_arch = "x86_64")]
            libc::SYS_open => self.check_open(t, libc::AT_FDCWD, a[0], a[1] as i32),

            libc::SYS_fcntl => check_fcntl(a[1] as i32),
            libc::SYS_ioctl => check_ioctl(a[1]),
            libc::SYS_prctl => check_prctl(a[0]),
            libc::SYS_prlimit64 => check_prlimit(t, a),
            libc::SYS_tgkill if a[0] as pid_t == t.pid => Decision::Allow,
            libc::SYS_tkill if (t.threads)(a[0] as pid_t) => Decision::Allow,
            _ => Decision::Kill(describe_forbidden(nr)),
        }
    }

    fn check_open(&self, t: &Tracee, dirfd: i32, path_addr: u64, flags: i32) -> Decision {
        let path = match sys::read_cstring(t.tid, path_addr) {
            Ok(p) => PathBuf::from(p),
            Err(_) => return Decision::Refuse(libc::EFAULT),
        };
        let writes = flags & libc::O_ACCMODE != libc::O_RDONLY
            || flags & (libc::O_CREAT | libc::O_TRUNC) != 0
            || flags & libc::O_TMPFILE == libc::O_TMPFILE;
        if writes {
            if path.starts_with("/proc/self/task") && path.ends_with("comm") {
                return Decision::Refuse(libc::EACCES);
            }
            if resolve_new(t, dirfd, &path).is_ok_and(|real| self.may_write(&real)) {
                return Decision::AllowThenVerifyFd { writes: true };
            }
            return Decision::Kill(format!("otwarcie pliku do zapisu: {}", path.display()));
        }

        match resolve(t, dirfd, &path) {
            Err(_) => Decision::AllowThenVerifyFd { writes: false },
            Ok(real) if self.may_read(t.pid, &real) => Decision::AllowThenVerifyFd { writes: false },
            Ok(real) => Decision::Kill(format!("odczyt pliku spoza listy dozwolonych: {}", real.display())),
        }
    }

    pub fn verify_opened_fd(&self, pid: pid_t, fd: i64, writes: bool) -> Result<(), String> {
        let target = fd_target(pid, fd as u64).map_err(|e| format!("nie da się sprawdzić deskryptora {fd}: {e}"))?;
        if writes {
            return if self.may_write(&target) {
                Ok(())
            } else {
                Err(format!("otwarcie pliku do zapisu: {}", target.display()))
            };
        }
        if self.may_read(pid, &target) {
            Ok(())
        } else {
            Err(format!("odczyt pliku spoza listy dozwolonych: {}", target.display()))
        }
    }

    fn may_read(&self, pid: pid_t, real: &Path) -> bool {
        if let Ok(own) = real.strip_prefix(format!("/proc/{pid}")) {
            let parts: Vec<_> = own.iter().filter_map(OsStr::to_str).collect();
            return match parts[..] {
                [file] => PROC_SELF_READABLE.contains(&file),
                ["task", _tid, file] => PROC_THREAD_READABLE.contains(&file),
                _ => false,
            };
        }
        real.ancestors().any(|dir| self.readable.contains(dir))
    }

    fn may_write(&self, real: &Path) -> bool {
        real.ancestors().any(|dir| self.writable.contains(dir))
    }

    fn is_writable_fd(&self, t: &Tracee, fd: u64) -> bool {
        !self.writable.is_empty() && fd_target(t.pid, fd).is_ok_and(|target| self.may_write(&target))
    }

    fn check_mmap(&self, a: &[u64; 6]) -> Decision {
        let flags = a[3] as i32;
        if flags & libc::MAP_ANONYMOUS != 0 && flags & libc::MAP_TYPE != libc::MAP_PRIVATE {
            let total = self.shared_memory.get().saturating_add(a[1]);
            if total > MAX_SHARED_MEMORY {
                let limit = MAX_SHARED_MEMORY >> 20;
                return Decision::Kill(format!("ponad {limit} MB anonimowej pamięci współdzielonej"));
            }
            self.shared_memory.set(total);
        }
        Decision::Allow
    }
}

fn check_clone(t: &Tracee, flags: u64) -> Decision {
    const REQUIRED: u64 =
        (libc::CLONE_VM | libc::CLONE_FS | libc::CLONE_FILES | libc::CLONE_SIGHAND | libc::CLONE_THREAD) as u64;
    const PERMITTED: u64 = REQUIRED
        | (libc::CLONE_SYSVSEM | libc::CLONE_SETTLS | libc::CLONE_PARENT_SETTID
            | libc::CLONE_CHILD_CLEARTID | libc::CLONE_DETACHED) as u64;

    if flags & libc::CLONE_THREAD as u64 == 0 {
        Decision::Kill("próba utworzenia nowego procesu".into())
    } else if flags & REQUIRED != REQUIRED || flags & !PERMITTED != 0 {
        Decision::Kill(format!("clone z niedozwolonymi flagami 0x{flags:x}"))
    } else if t.thread_count >= MAX_THREADS {
        Decision::Refuse(libc::EAGAIN)
    } else {
        Decision::Allow
    }
}

fn check_sched(t: &Tracee, nr: u64, a: &[u64; 6]) -> Decision {
    let tid = a[0] as pid_t;
    if tid != 0 && !(t.threads)(tid) {
        return Decision::Kill(format!("{} na obcym procesie {tid}", name_of(nr)));
    }
    let realtime = nr as c_long == libc::SYS_sched_setscheduler && a[1] as i32 != libc::SCHED_OTHER;
    if realtime { Decision::Refuse(libc::EPERM) } else { Decision::Allow }
}

fn check_write(t: &Tracee, nr: u64, fd: u64) -> Decision {
    if fd == 1 || fd == 2 {
        return Decision::Allow;
    }
    let Ok(target) = fd_target(t.pid, fd) else {
        return Decision::Allow;
    };
    let is_pipe = target.as_os_str().as_bytes().starts_with(b"pipe:");
    let is_output = [1, 2].iter().any(|&out| fd_target(t.pid, out).is_ok_and(|p| p == target));
    if is_pipe || is_output {
        Decision::Allow
    } else {
        Decision::Kill(format!("{} do deskryptora {fd} ({})", name_of(nr), target.display()))
    }
}

fn check_fcntl(cmd: i32) -> Decision {
    match cmd {
        libc::F_DUPFD | libc::F_DUPFD_CLOEXEC | libc::F_GETFD | libc::F_SETFD | libc::F_GETFL
        | libc::F_SETFL | libc::F_GETLK | libc::F_SETLK => Decision::Allow,
        _ => Decision::Kill(format!("fcntl z komendą {cmd}")),
    }
}

fn check_ioctl(cmd: u64) -> Decision {
    const TCGETS: u64 = 0x5401;
    const TIOCGPGRP: u64 = 0x540f;
    const TIOCGWINSZ: u64 = 0x5413;
    const TCGETS2: u64 = 0x802c_542a;
    match cmd {
        TCGETS | TCGETS2 | TIOCGPGRP | TIOCGWINSZ => Decision::Allow,
        _ => Decision::Kill(format!("ioctl z komendą 0x{cmd:x}")),
    }
}

fn check_prctl(option: u64) -> Decision {
    const PR_SET_VMA: i32 = 0x5356_4d41;
    match option as i32 {
        libc::PR_SET_NAME | libc::PR_GET_NAME | PR_SET_VMA => Decision::Allow,
        other => Decision::Kill(format!("prctl z opcją {other}")),
    }
}

fn check_prlimit(t: &Tracee, a: &[u64; 6]) -> Decision {
    let own = a[0] == 0 || a[0] as pid_t == t.pid;
    let only_reads = a[2] == 0;
    let nofile = a[1] as i32 == libc::RLIMIT_NOFILE;
    if own && (only_reads || nofile) {
        Decision::Allow
    } else {
        Decision::Kill("prlimit64 próbuje zmienić limity".into())
    }
}

fn resolve(t: &Tracee, dirfd: i32, path: &Path) -> io::Result<PathBuf> {
    let absolute = if path.is_absolute() {
        path.to_path_buf()
    } else if dirfd == libc::AT_FDCWD {
        fs::read_link(format!("/proc/{}/cwd", t.pid))?.join(path)
    } else {
        fd_target(t.pid, dirfd as u64)?.join(path)
    };
    let translated = if let Ok(rest) = absolute.strip_prefix("/proc/self") {
        Path::new("/proc").join(t.pid.to_string()).join(rest)
    } else if let Ok(rest) = absolute.strip_prefix("/proc/thread-self") {
        Path::new("/proc").join(format!("{}/task/{}", t.pid, t.tid)).join(rest)
    } else {
        absolute
    };
    fs::canonicalize(translated)
}

fn resolve_new(t: &Tracee, dirfd: i32, path: &Path) -> io::Result<PathBuf> {
    resolve(t, dirfd, path).or_else(|e| {
        let (Some(dir), Some(name)) = (path.parent(), path.file_name()) else { return Err(e) };
        let real = resolve(t, dirfd, dir)?.join(name);
        if real.is_symlink() { Err(e) } else { Ok(real) }
    })
}

fn fd_target(pid: pid_t, fd: u64) -> io::Result<PathBuf> {
    fs::read_link(format!("/proc/{pid}/fd/{}", fd as i32))
}

fn describe_forbidden(nr: u64) -> String {
    let what = match nr as c_long {
        libc::SYS_socket | libc::SYS_socketpair | libc::SYS_connect | libc::SYS_bind => "dostęp do sieci: ",
        libc::SYS_execve | libc::SYS_execveat => "próba uruchomienia innego programu: ",
        #[cfg(target_arch = "x86_64")]
        libc::SYS_fork | libc::SYS_vfork => "próba utworzenia nowego procesu: ",
        _ => "",
    };
    format!("{what}zabroniony syscall {} ({nr})", name_of(nr))
}

macro_rules! find_name {
    ($nr:expr; $($(#[$cfg:meta])* $name:ident),* $(,)?) => {
        match $nr {
            $($(#[$cfg])* libc::$name => stringify!($name).strip_prefix("SYS_"),)*
            _ => None,
        }
    };
}

pub fn name_of(nr: u64) -> String {
    let name = find_name!(nr as c_long;
        SYS_read, SYS_write, SYS_readv, SYS_writev, SYS_pread64, SYS_pwrite64, SYS_preadv, SYS_pwritev,
        SYS_openat, SYS_openat2, SYS_close, SYS_close_range, SYS_lseek, SYS_dup, SYS_dup3, SYS_fcntl, SYS_ioctl,
        SYS_flock, SYS_fadvise64, SYS_fallocate, SYS_ftruncate, SYS_truncate, SYS_fsync, SYS_fdatasync,
        SYS_fstat, SYS_newfstatat, SYS_statx, SYS_statfs, SYS_fstatfs, SYS_readlinkat, SYS_faccessat,
        SYS_faccessat2, SYS_getdents64, SYS_getcwd, SYS_chdir, SYS_fchdir, SYS_mkdirat, SYS_unlinkat,
        SYS_renameat2, SYS_linkat, SYS_symlinkat, SYS_fchmod, SYS_fchmodat, SYS_fchown, SYS_fchownat,
        SYS_utimensat, SYS_copy_file_range, SYS_sendfile, SYS_memfd_create, SYS_inotify_init1,
        SYS_inotify_add_watch, SYS_mmap, SYS_munmap, SYS_mprotect, SYS_mremap, SYS_brk, SYS_madvise,
        SYS_mlock, SYS_msync, SYS_membarrier, SYS_get_mempolicy, SYS_set_mempolicy, SYS_mbind,
        SYS_futex, SYS_set_robust_list, SYS_set_tid_address, SYS_rseq, SYS_sched_yield,
        SYS_sched_getaffinity, SYS_sched_setaffinity, SYS_sched_getparam, SYS_sched_getscheduler,
        SYS_sched_setscheduler, SYS_sched_get_priority_max, SYS_sched_get_priority_min, SYS_setpriority, SYS_getpriority, SYS_rt_sigaction, SYS_rt_sigprocmask,
        SYS_rt_sigreturn, SYS_rt_sigtimedwait, SYS_sigaltstack, SYS_restart_syscall, SYS_kill, SYS_tkill,
        SYS_tgkill, SYS_exit, SYS_exit_group, SYS_clone, SYS_clone3, SYS_execve, SYS_execveat, SYS_wait4,
        SYS_waitid, SYS_getpid, SYS_gettid, SYS_getppid, SYS_getuid, SYS_geteuid, SYS_getgid, SYS_getegid,
        SYS_getgroups, SYS_setuid, SYS_setgid, SYS_setpgid, SYS_getpgid, SYS_setsid, SYS_getsid, SYS_uname,
        SYS_sysinfo, SYS_getrusage, SYS_prlimit64, SYS_prctl, SYS_ptrace, SYS_seccomp, SYS_bpf,
        SYS_process_vm_readv, SYS_process_vm_writev, SYS_unshare, SYS_setns, SYS_mount, SYS_chroot,
        SYS_getrandom, SYS_clock_gettime, SYS_clock_getres, SYS_clock_nanosleep, SYS_nanosleep,
        SYS_gettimeofday, SYS_timerfd_create, SYS_eventfd2, SYS_pipe2, SYS_ppoll, SYS_pselect6,
        SYS_epoll_create1, SYS_epoll_ctl, SYS_epoll_pwait, SYS_io_uring_setup, SYS_socket, SYS_socketpair,
        SYS_connect, SYS_bind, SYS_listen, SYS_accept, SYS_accept4, SYS_sendto, SYS_recvfrom, SYS_sendmsg,
        SYS_recvmsg, SYS_shutdown, SYS_getsockname, SYS_getpeername, SYS_setsockopt, SYS_getsockopt,
        #[cfg(target_arch = "x86_64")] SYS_open,
        #[cfg(target_arch = "x86_64")] SYS_creat,
        #[cfg(target_arch = "x86_64")] SYS_stat,
        #[cfg(target_arch = "x86_64")] SYS_lstat,
        #[cfg(target_arch = "x86_64")] SYS_access,
        #[cfg(target_arch = "x86_64")] SYS_readlink,
        #[cfg(target_arch = "x86_64")] SYS_poll,
        #[cfg(target_arch = "x86_64")] SYS_select,
        #[cfg(target_arch = "x86_64")] SYS_pipe,
        #[cfg(target_arch = "x86_64")] SYS_dup2,
        #[cfg(target_arch = "x86_64")] SYS_fork,
        #[cfg(target_arch = "x86_64")] SYS_vfork,
        #[cfg(target_arch = "x86_64")] SYS_mkdir,
        #[cfg(target_arch = "x86_64")] SYS_rmdir,
        #[cfg(target_arch = "x86_64")] SYS_unlink,
        #[cfg(target_arch = "x86_64")] SYS_rename,
        #[cfg(target_arch = "x86_64")] SYS_chmod,
        #[cfg(target_arch = "x86_64")] SYS_time,
        #[cfg(target_arch = "x86_64")] SYS_getrlimit,
        #[cfg(target_arch = "x86_64")] SYS_arch_prctl,
        #[cfg(target_arch = "x86_64")] SYS_epoll_wait,
    );
    name.map_or_else(|| format!("syscall_{nr}"), str::to_owned)
}
