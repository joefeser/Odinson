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

start() { # sample
  publish "$1"
  : > "$work/server.log"
  (cd "$work/$1" && exec "./$1") >> "$work/server.log" 2>&1 &
  server=$!
  for ((i = 0; i < 100; i++)); do
    if grep -q 'Now listening' "$work/server.log"; then break; fi
    sleep 0.1
  done
}

stop() {
  kill "$server"
  wait "$server" 2> /dev/null || true
  server=''
}

ask() { # status, curl's arguments
  local expected="$1" answer
  shift
  answer="$(curl -s -w ' %{http_code}' "$@")"
  if [[ "$answer" != $expected ]]; then
    echo "curl $*: expected '$expected', got '$answer'" >&2
    return 1
  fi
}

start WebApi
publish HttpClient
check HttpClient
stop

# The same requests to both: right, unknown, wrong in two ways, null, empty and not declared as JSON.
orders=http://localhost:5080/orders
for sample in WebApiBodies Mvc; do
  start "$sample"
  send=(-H 'Content-Type: application/json' "$orders" -d)
  ask ' 201' "${send[@]}" '{"id":7,"customer":"Ada","total":12.5}'
  ask '{"id":7,"customer":"Ada","total":12.5} 200' "$orders/7"
  ask '* 404' "$orders/8"
  ask '*$.id*400' "${send[@]}" '{"id":"seven"}'
  ask '* 400' "${send[@]}" '{"id":7'
  ask '* 400' "${send[@]}" 'null'
  ask '* 400' "${send[@]}" ''
  ask '* 415' -H 'Content-Type: text/plain' "$orders" -d '{"id":7,"customer":"Ada","total":12.5}'
  stop
  echo "$sample: as expected"
done
