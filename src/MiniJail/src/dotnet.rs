
use std::env;
use std::ffi::OsString;
use std::fs;
use std::path::{Path, PathBuf};

pub struct Launch {
    pub exe: PathBuf,
    pub args: Vec<OsString>,
    pub env: Vec<(&'static str, OsString)>,
    pub readable: Vec<PathBuf>,
}

pub fn prepare(program: &Path, args: &[OsString], dotnet: Option<&Path>, memory_mb: u64) -> Result<Launch, String> {
    let program = fs::canonicalize(program).map_err(|e| format!("{}: {e}", program.display()))?;
    if !program.is_file() {
        return Err(format!("{} nie jest plikiem", program.display()));
    }
    let program_dir = program.parent().unwrap_or(Path::new("/")).to_path_buf();
    let mut readable = vec![program_dir];
    let mut env = environment(memory_mb);

    let dotnet = find_dotnet(dotnet)?;
    if let Some(root) = dotnet.as_deref().and_then(Path::parent) {
        env.push(("DOTNET_ROOT", root.into()));
        readable.push(root.to_path_buf());
    }

    let is_dll = program.extension().is_some_and(|e| e.eq_ignore_ascii_case("dll"));
    let (exe, args) = if is_dll {
        let host = dotnet.ok_or("nie znaleziono dotnet — podaj ścieżkę przez --dotnet")?;
        (host, [&[program.into_os_string()], args].concat())
    } else {
        (program, args.to_vec())
    };
    Ok(Launch { exe, args, env, readable })
}

fn environment(memory_mb: u64) -> Vec<(&'static str, OsString)> {
    let mut env: Vec<(&'static str, OsString)> = vec![
        ("DOTNET_EnableDiagnostics", "0".into()),
        ("DOTNET_EnableWriteXorExecute", "0".into()),
        ("DOTNET_gcServer", "0".into()),
        ("DOTNET_gcConcurrent", "0".into()),
        ("DOTNET_GCHeapHardLimit", format!("{:x}", memory_mb << 20).into()),
        ("DOTNET_Thread_DefaultStackSize", "180000".into()),
        ("DOTNET_TieredPGO", "0".into()),
        ("DOTNET_GCgen0size", "4000000".into()),
        ("HOME", "/".into()),
    ];
    const INVARIANT: &str = "DOTNET_SYSTEM_GLOBALIZATION_INVARIANT";
    if let Some(value) = env::var_os(INVARIANT) {
        env.push((INVARIANT, value));
    }
    env
}

fn find_dotnet(explicit: Option<&Path>) -> Result<Option<PathBuf>, String> {
    if let Some(path) = explicit {
        return fs::canonicalize(path).map(Some).map_err(|e| format!("{}: {e}", path.display()));
    }
    let from_root = env::var_os("DOTNET_ROOT").map(PathBuf::from);
    let from_path = env::var_os("PATH").map(|p| env::split_paths(&p).collect::<Vec<_>>()).unwrap_or_default();
    let known = ["/usr/share/dotnet", "/usr/lib/dotnet", "/usr/local/share/dotnet"].map(PathBuf::from);
    Ok(from_root
        .into_iter()
        .chain(from_path)
        .chain(known)
        .filter_map(|dir| fs::canonicalize(dir.join("dotnet")).ok())
        .find(|p| p.is_file()))
}
