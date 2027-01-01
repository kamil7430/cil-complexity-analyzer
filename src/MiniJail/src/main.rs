#[cfg(not(all(target_os = "linux", any(target_arch = "x86_64", target_arch = "aarch64"))))]
compile_error!("MiniJail działa tylko na Linux x86_64 lub ARM64 (zob. .cargo/config.toml)");

mod dotnet;
mod jail;
mod policy;
mod results;
mod sys;

use std::env;
use std::ffi::OsString;
use std::fs::{self, File};
use std::io::{self, Write};
use std::path::PathBuf;
use std::process::ExitCode;
use std::time::Duration;

use jail::{Limits, Report, Verdict};
use policy::Policy;

const USAGE: &str = "Użycie: minijail [opcje] -- <program.dll | plik wykonywalny .NET> [argumenty...]

  --stdin F        plik podany programowi na wejście (domyślnie puste)
  --cpu S          limit czasu CPU w sekundach (2)
  --wall MS        limit czasu ściennego w milisekundach (5000)
  --mem MB         limit pamięci programu (256)
  --out KB         limit stdout i stderr, każdego z osobna (1024)
  --allow-read P   dodatkowy plik lub katalog do odczytu; można powtarzać
  --allow-write D  katalog, w którym program może tworzyć i nadpisywać pliki; można powtarzać
  --results D      katalog wyników 0.json, 1.json, …: program może w nim pisać, a gdy zginie,
                   jail dopisze powód jako wynik testu, w którym to się stało
  --dotnet P       ścieżka do dotnet (domyślnie DOTNET_ROOT, PATH, /usr/share/dotnet…)
  --trace          wypisuj każdy syscall na stderr

Zmienna MINIJAIL_TESTS=MS:MB,MS:MB,… uruchamia program osobno dla każdego testu, z numerem testu
jako ostatnim argumentem. MS to limit czasu CPU i ściennego, MB to limit pamięci tego testu.
W katalogu --results program może wtedy pisać tylko do pliku swojego testu.";

const TESTS: &str = "MINIJAIL_TESTS";
const EXIT_JAIL_ERROR: u8 = 10;

struct Options {
    program: PathBuf,
    args: Vec<OsString>,
    stdin: PathBuf,
    limits: Limits,
    allow_read: Vec<PathBuf>,
    allow_write: Vec<PathBuf>,
    results: Option<PathBuf>,
    test: Option<usize>,
    dotnet: Option<PathBuf>,
    trace: bool,
}

fn main() -> ExitCode {
    let mut options = match parse(env::args_os().skip(1)) {
        Ok(options) => options,
        Err(message) => {
            eprintln!("{message}\n{USAGE}");
            return ExitCode::from(EXIT_JAIL_ERROR);
        }
    };
    if let Some(tests) = env::var_os(TESTS) {
        run_tests(&mut options, &tests.to_string_lossy());
        return ExitCode::SUCCESS;
    }
    let outcome = execute(&options);
    let failure = match &outcome {
        Ok(report) if report.verdict == Verdict::Ok => None,
        Ok(report) if report.verdict == Verdict::RuntimeError && report.signal == 0 => None,
        Ok(report) => Some(summary(report)),
        Err(message) => Some(format!("minijail: {message}")),
    };
    if let (Some(dir), Some(reason)) = (&options.results, failure)
        && let Err(e) = results::fail_current(dir, &reason)
    {
        eprintln!("minijail: nie udało się zapisać wyniku w {}: {e}", dir.display());
    }
    match outcome {
        Ok(report) => {
            print(&report);
            ExitCode::from(match report.verdict {
                Verdict::Ok => 0,
                Verdict::RuntimeError => 1,
                Verdict::SecurityViolation => 2,
                Verdict::TimeLimit => 3,
                Verdict::OutputLimit => 4,
                Verdict::MemoryLimit => 5,
            })
        }
        Err(message) => {
            eprintln!("minijail: {message}");
            ExitCode::from(EXIT_JAIL_ERROR)
        }
    }
}

fn run_tests(options: &mut Options, tests: &str) {
    let args = options.args.clone();
    for (test, limits) in tests.split(',').enumerate() {
        options.args = [&args[..], &[test.to_string().into()]].concat();
        options.test = Some(test);
        let reason = match set_limits(&mut options.limits, limits).and_then(|()| execute(options)) {
            Ok(report) => {
                print(&report);
                match report.verdict {
                    Verdict::Ok => "program zakończył się bez zapisania wyniku".into(),
                    _ => summary(&report),
                }
            }
            Err(message) => format!("minijail: {message}"),
        };
        if let Some(dir) = &options.results
            && let Err(e) = results::fail_if_missing(dir, test, &reason)
        {
            eprintln!("minijail: nie udało się zapisać wyniku w {}: {e}", dir.display());
        }
    }
}

fn set_limits(limits: &mut Limits, test: &str) -> Result<(), String> {
    let (timeout, memory) = test.split_once(':').ok_or(format!("{TESTS}: oczekiwano MS:MB, jest {test}"))?;
    let timeout_ms = number(TESTS, timeout.into())?;
    limits.cpu_seconds = timeout_ms.div_ceil(1000);
    limits.wall = Duration::from_millis(timeout_ms);
    limits.memory_mb = number(TESTS, memory.into())?;
    Ok(())
}

fn parse(mut argv: impl Iterator<Item = OsString>) -> Result<Options, String> {
    let mut options = Options {
        program: PathBuf::new(),
        args: Vec::new(),
        stdin: "/dev/null".into(),
        limits: Limits { cpu_seconds: 2, wall: Duration::from_millis(5000), memory_mb: 256, output_kb: 1024 },
        allow_read: Vec::new(),
        allow_write: Vec::new(),
        results: None,
        test: None,
        dotnet: None,
        trace: false,
    };
    loop {
        let flag = argv.next().ok_or("brak programu do uruchomienia")?;
        let flag = flag.to_str().unwrap_or_default();
        let mut value = || argv.next().ok_or(format!("brak wartości dla {flag}"));
        match flag {
            "--stdin" => options.stdin = value()?.into(),
            "--cpu" => options.limits.cpu_seconds = number(flag, value()?)?,
            "--wall" => options.limits.wall = Duration::from_millis(number(flag, value()?)?),
            "--mem" => options.limits.memory_mb = number(flag, value()?)?,
            "--out" => options.limits.output_kb = number(flag, value()?)?,
            "--allow-read" => options.allow_read.push(value()?.into()),
            "--allow-write" => options.allow_write.push(value()?.into()),
            "--results" => options.results = Some(value()?.into()),
            "--dotnet" => options.dotnet = Some(value()?.into()),
            "--trace" => options.trace = true,
            "--" => break,
            other => return Err(format!("nieznana opcja {other}")),
        }
    }
    options.program = argv.next().ok_or("brak programu do uruchomienia")?.into();
    options.args = argv.collect();
    Ok(options)
}

fn number(flag: &str, value: OsString) -> Result<u64, String> {
    value
        .to_str()
        .and_then(|v| v.parse().ok())
        .filter(|n| (1..=1 << 32).contains(n))
        .ok_or(format!("{flag}: oczekiwano dodatniej liczby całkowitej"))
}

fn execute(options: &Options) -> Result<Report, String> {
    let launch =
        dotnet::prepare(&options.program, &options.args, options.dotnet.as_deref(), options.limits.memory_mb)?;
    let stdin = File::open(&options.stdin).map_err(|e| format!("{}: {e}", options.stdin.display()))?;

    let mut readable = launch.readable.clone();
    readable.extend(canonicalize_all(&options.allow_read)?);
    let mut writable = canonicalize_all(&options.allow_write)?;
    let results = canonicalize_all(options.results.as_slice())?;
    if let Some(file) = writable.iter().chain(&results).find(|p| !p.is_dir()) {
        return Err(format!("{} nie jest katalogiem", file.display()));
    }
    writable.extend(results.into_iter().map(|dir| match options.test {
        Some(test) => results::result_path(&dir, test),
        None => dir,
    }));
    jail::run(&launch, &options.limits, &Policy::new(readable, writable), stdin, options.trace)
        .map_err(|e| format!("{}: {e}", launch.exe.display()))
}

fn canonicalize_all(paths: &[PathBuf]) -> Result<Vec<PathBuf>, String> {
    paths.iter().map(|path| fs::canonicalize(path).map_err(|e| format!("{}: {e}", path.display()))).collect()
}

fn summary(r: &Report) -> String {
    let separator = if r.detail.is_empty() { "" } else { " — " };
    format!("{:?}{separator}{}", r.verdict, r.detail)
}

fn print(r: &Report) {
    let exit = if r.signal != 0 { format!("sygnał {}", r.signal) } else { format!("kod {}", r.exit_code) };
    let mut text = format!(
        "verdict : {}\nexit    : {exit}\n\
         cpu     : {:.3} s   wall: {:.3} s   maxrss: {} KB   syscalli: {}\n",
        summary(r),
        r.cpu.as_secs_f64(),
        r.wall.as_secs_f64(),
        r.max_rss_kb,
        r.syscalls
    );
    for (name, output) in [("stdout", &r.stdout), ("stderr", &r.stderr)] {
        if !output.is_empty() {
            text += &format!("{name}  :\n    {}\n", output.trim_end().replace('\n', "\n    "));
        }
    }
    let _ = io::stdout().write_all(text.as_bytes());
}
