#!/usr/bin/env bash
# Counts the instructions of each benchmark with Linux perf, as the difference of a short and a long run. Unlike time,
# the result hardly depends on what else the machine does. DOTNET_ROLL_FORWARD=LatestMajor uses the newest .NET.
# On processors with two kinds of cores: EVENT=cpu_core/instructions/u taskset -c <fast cores> ...
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/Odinson.Benchmarks"
dotnet build -c Release -v q -nologo >&2
export DOTNET_TieredPGO=0 DOTNET_TieredCompilation=0
result="$(mktemp)"
trap 'rm -f "$result"' EXIT

count() {
  perf stat -x, -e "${EVENT:-instructions:u}" -o "$result" dotnet bin/Release/net10.0/Odinson.Benchmarks.dll repeat "$1" "$2" > /dev/null
  awk -F, '$1 ~ /^[0-9]+$/ { sum += $1 } END { print sum }' "$result"
}

for size in Event:200000 Order:20000 Catalog:20; do
  for direction in Read Write; do
    for library in SystemTextJson Odinson; do
      name="$direction${size%%:*}$library" times="${size##*:}"
      few=$(count "$name" "$times")
      many=$(count "$name" $((times * 4)))
      printf '%-28s %14d\n' "$name" $(((many - few) / (times * 3)))
    done
  done
done
