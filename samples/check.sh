#!/usr/bin/env bash
# Builds and runs the samples and compares what each prints with its output.txt.
#   check.sh            with the published package
#   check.sh VERSION    with the package of that version in the artifacts folder
# WebAssembly is left out, because it needs another SDK.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"
work="$(mktemp -d)"
server=''
trap 'if [[ -n "$server" ]]; then kill "$server" 2> /dev/null || true; fi; rm -rf "$work"' EXIT

publish() { # sample
  dotnet publish "$1" -c Release -o "$work/$1" --use-current-runtime -v q -nologo ${version:+"-p:OdinsonVersion=$version"}
}

check() { # sample
  "$work/$1/$1" | diff -u "$1/output.txt" -
  echo "$1: as expected"
}

version="${1:-}"
for sample in FirstSteps Streaming NativeAot; do
  publish "$sample"
  check "$sample"
done

publish WebApi
publish HttpClient
"$work/WebApi/WebApi" > "$work/server.log" &
server=$!
for ((i = 0; i < 100; i++)); do
  if grep -q 'Now listening' "$work/server.log"; then break; fi
  sleep 0.1
done
check HttpClient
