#!/bin/sh
# Uruchamia programy z tests/bin/ pod minijailem i porównuje werdykty.
# Użycie (na Linuksie z runtime'em .NET 10): tests/run.sh <ścieżka do minijail>
set -u
minijail=${1:?podaj ścieżkę do binarki minijail}
cd "$(dirname "$0")"
failed=0
pwned=/tmp/minijail-pwned # tu pisze evil_write
elsewhere=$(mktemp -d /var/tmp/minijail.XXXXXX)
results=$(mktemp -d)
trap 'rm -rf "$pwned" "$elsewhere" "$results"' EXIT
rm -f "$pwned"

# expect <program> <werdykt> <fragment wyjścia> [opcje minijaila...]
expect() {
    program=$1 verdict=$2 text=$3
    shift 3
    output=$("$minijail" --stdin in.txt "$@" -- "bin/$program/$program.dll" 2>&1)
    case $output in
        "verdict : $verdict"*"$text"*) echo "ok    $program" ;;
        *) echo "BŁĄD  $program: oczekiwano $verdict i \"$text\""; echo "$output"; failed=1 ;;
    esac
}

expect ok           Ok                "42"
expect threads      Ok                "500000"
expect load_stream  Ok                "załadowano load_stream"
expect exception    RuntimeError      "ups"
expect evil_file    SecurityViolation "/etc/passwd"
expect evil_file    Ok                "root" --allow-read /etc/passwd
expect evil_write   SecurityViolation "/tmp/minijail-pwned"
expect evil_write   SecurityViolation "/tmp/minijail-pwned" --allow-write "$elsewhere"
expect evil_write   Ok                "zapisano" --allow-write /tmp
expect evil_write   Ok                "zapisano" --allow-write /tmp # nadpisanie istniejącego pliku
ln -sf "$elsewhere/nowy" "$pwned" # wiszący symlink poza dozwolony katalog
expect evil_write   SecurityViolation "/tmp/minijail-pwned" --allow-write /tmp
[ -e "$elsewhere/nowy" ] && { echo "BŁĄD  evil_write utworzył plik przez symlink"; failed=1; }
expect evil_net     SecurityViolation "socket"
expect evil_process SecurityViolation "nowego procesu"
expect evil_syscall SecurityViolation "kill"
expect limit_cpu    TimeLimit         "CPU (1 s)" --cpu 1
expect limit_wall   TimeLimit         "ściennego (1000 ms)" --wall 1000
expect limit_memory MemoryLimit       "128 MB" --mem 128
expect limit_shared_memory SecurityViolation "16 MB"
expect limit_output OutputLimit       "64 KB" --out 64

# --results: gdy program zginie, jail dopisuje dokładnie jeden wynik, pierwszy brakujący
result() {
    case $(cat "$results/$1" 2>&1) in
        "$2") echo "ok    results/$1" ;;
        *) echo "BŁĄD  results/$1: oczekiwano $2"; cat "$results/$1"; failed=1 ;;
    esac
}
echo gotowe > "$results/0.json"
: > "$results/1.json" # program zginął w trakcie zapisu
expect ok           Ok                "42" --results "$results"
expect exit_code    RuntimeError      "kod 3" --results "$results" # program sam zgłasza swoje błędy
result 1.json ""
expect evil_file    SecurityViolation "/etc/passwd" --results "$results"
result 0.json gotowe
result 1.json '{"Success":false,"MeasuredComplexity":null,"Message":"SecurityViolation — odczyt pliku spoza listy dozwolonych: /etc/passwd"}'
[ "$(ls "$results" | wc -l)" -eq 2 ] || { echo "BŁĄD  results: za dużo plików"; ls "$results"; failed=1; }
exit $failed
