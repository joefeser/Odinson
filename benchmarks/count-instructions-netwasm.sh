#!/usr/bin/env bash
# The same as count-instructions.sh for WebAssembly: compiles the benchmarks with NetWasm, runs them in wasmtime, and
# counts the processor's instructions of each operation as the difference of a short and a long run.
#   EVENT=cpu_core/instructions/u   on processors with two kinds of cores, together with taskset -c <fast cores>
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/Odinson.WasmBenchmarks"
rounds=5
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
dotnet publish -c Release -o "$work/program" -v q -nologo >&2
wasmtime compile -W exceptions=y "$work/program/Odinson.WasmBenchmarks.wasm" -o "$work/program.cwasm"

count() { # operation times
  perf stat -x, -e "${EVENT:-instructions:u}" -o "$work/result" \
    wasmtime run -Sp3 -W exceptions=y --allow-precompiled "$work/program.cwasm" "$1" "$2" > "$work/printed" 2> "$work/messages" || { cat "$work/messages" >&2; exit 1; }
  awk -F, '$1 ~ /^[0-9]+$/ { sum += $1 } END { print sum }' "$work/result"
}

for size in Event:200000 Order:5000 Catalog:5; do
  for direction in Read Write; do
    for library in SystemTextJson Odinson; do
      name="$direction${size%%:*}$library" times="${size##*:}"
      few=$(count "$name" "$times")
      many=$(count "$name" $((times * 4)))
      printf '%-28s %12d instructions   %s\n' "$name" $(((many - few) / (times * 3 * rounds))) "$(cut -d' ' -f2- "$work/printed")"
    done
  done
done
