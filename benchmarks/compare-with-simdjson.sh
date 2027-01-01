#!/usr/bin/env bash
# Reads simdjson's twitter.json with Odinson, System.Text.Json and simdjson, a fast JSON parser for C++
# (https://github.com/simdjson/simdjson), in turn. All of them have to get the same. Needs a C++ compiler and curl.
# ROUNDS says how often, SIMDJSON where simdjson.h, simdjson.cpp and twitter.json are, if they are there already.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/Odinson.SimdjsonBenchmarks"
version=v5.6.1
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

files="${SIMDJSON:-$work}"
if [[ -z "${SIMDJSON:-}" ]]; then
  for file in singleheader/simdjson.h singleheader/simdjson.cpp jsonexamples/twitter.json; do
    curl -fsSL "https://raw.githubusercontent.com/simdjson/simdjson/$version/$file" -o "$work/$(basename "$file")"
  done
fi

# On x64 all of them for processors with AVX2. Native AOT leaves it out otherwise, and simdjson's on-demand mode too.
processor=native
options=(${PUBLISH_OPTIONS:-})
if [[ "$(uname -m)" == x86_64 ]]; then
  processor=x86-64-v3
  options+=(-p:IlcInstructionSet=x86-64-v3)
fi

compiler="${CXX:-$(command -v clang++ || command -v g++)}"
"$compiler" -std=c++20 -O3 -march="$processor" -DNDEBUG -I "$files" "$here/simdjson.cpp" "$files/simdjson.cpp" -o "$work/simdjson"
dotnet publish "$here" -c Release -o "$work/dotnet" --use-current-runtime -v q -nologo "${options[@]}" >&2

for ((round = 0; round < ${ROUNDS:-6}; round++)); do
  "$work/simdjson" checked "$files/twitter.json"
  "$work/dotnet/Odinson.SimdjsonBenchmarks" Odinson "$files/twitter.json"
  "$work/dotnet/Odinson.SimdjsonBenchmarks" SystemTextJson "$files/twitter.json"
  "$work/simdjson" on-demand "$files/twitter.json"
done | tee "$work/times"

if [[ "$(sed 's/.*sum //' "$work/times" | sort -u | wc -l)" != 1 ]]; then
  echo 'They did not read the same.' >&2
  exit 1
fi
