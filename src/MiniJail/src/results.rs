use std::fs;
use std::io;
use std::path::{Path, PathBuf};

pub fn fail_current(dir: &Path, reason: &str) -> io::Result<()> {
    (0..).map(|test| result_path(dir, test)).find(is_missing).map_or(Ok(()), |path| write(dir, &path, reason))
}

pub fn fail_if_missing(dir: &Path, test: usize, reason: &str) -> io::Result<()> {
    let path = result_path(dir, test);
    if is_missing(&path) { write(dir, &path, reason) } else { Ok(()) }
}

pub fn result_path(dir: &Path, test: usize) -> PathBuf {
    dir.join(format!("{test}.json"))
}

fn is_missing(path: &PathBuf) -> bool {
    !fs::metadata(path).is_ok_and(|m| m.len() > 0)
}

fn write(dir: &Path, path: &Path, reason: &str) -> io::Result<()> {
    let json = format!(r#"{{"Success":false,"MeasuredComplexity":null,"Message":"{}"}}"#, escape(reason));
    let unfinished = dir.join("unfinished.tmp");
    fs::write(&unfinished, json)?;
    fs::rename(&unfinished, path)
}

fn escape(text: &str) -> String {
    let mut escaped = String::new();
    for c in text.chars() {
        match c {
            '"' | '\\' => escaped.extend(['\\', c]),
            c if c < ' ' => escaped.push_str(&format!("\\u{:04x}", c as u32)),
            c => escaped.push(c),
        }
    }
    escaped
}
