use std::fs;
use std::io;
use std::path::{Path, PathBuf};

pub fn fail_current(dir: &Path, reason: &str) -> io::Result<()> {
    let json = format!(r#"{{"Success":false,"MeasuredComplexity":null,"Message":"{}"}}"#, escape(reason));
    let is_missing = |path: &PathBuf| !fs::metadata(path).is_ok_and(|m| m.len() > 0);
    if let Some(path) = (0..).map(|number| dir.join(format!("{number}.json"))).find(is_missing) {
        let unfinished = dir.join("unfinished.tmp");
        fs::write(&unfinished, json)?;
        fs::rename(&unfinished, path)?;
    }
    Ok(())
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
