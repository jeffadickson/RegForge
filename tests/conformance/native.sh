set -eu
test -d tests/conformance
test -d runtime/python
p="$1"
test -d "$p/sw/c" && test -d "$p/sw/cpp" || exit 2
test -d /tmp
d=$(mktemp -d /tmp/regforge-abi.XXXXXXXX)
test -d "$d"
c=tests/conformance
flags=(-Wall -Wextra -Werror -pedantic -fsanitize=undefined,float-cast-overflow -fno-sanitize-recover=all)
gcc -std=c99 "${flags[@]}" -I"$p/sw/c" "$c/conversions.c" -o "$d/c"
"$d/c" < "$c/vectors.txt"
g++ -x c++ -std=c++20 -fno-rtti -fno-exceptions "${flags[@]}" -I"$p/sw/cpp" "$c/conversions.c" -o "$d/cpp"
"$d/cpp" < "$c/vectors.txt"
PYTHONPATH=runtime/python python3 -B "$c/test_conversions.py" "$p/config/numeric_probe.regmap.json"
if command -v rustc >/dev/null; then
    rustc --edition 2021 -D warnings --crate-type lib --crate-name numeric_probe "$p/sw/rust/numeric_probe_regs.rs" -o "$d/libnumeric_probe.rlib"
    rustc --edition 2021 -D warnings --extern numeric_probe="$d/libnumeric_probe.rlib" "$c/conversions.rs" -o "$d/rust"
    "$d/rust" < "$c/vectors.txt"
else
    # WSL can use the Windows compiler and its native linker.
    rustc.exe --edition 2021 -D warnings --crate-type lib --crate-name numeric_probe "$(wslpath -w "$p/sw/rust/numeric_probe_regs.rs")" -o "$(wslpath -w "$p/libnumeric_probe.rlib")"
    rustc.exe --edition 2021 -D warnings --extern numeric_probe="$(wslpath -w "$p/libnumeric_probe.rlib")" "$(wslpath -w "$c/conversions.rs")" -o "$(wslpath -w "$p/conversions.exe")"
    "$p/conversions.exe" < "$c/vectors.txt"
fi
