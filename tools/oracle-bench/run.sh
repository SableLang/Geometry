#!/bin/sh
# Times Vixen's C# on the inputs of benches/ with BenchmarkDotNet, for the
# Sable benchmarks to be held to on the same machine (#44):
#
#     tools/oracle-bench/run.sh --vixen ~/Projects/Vixen [BenchmarkDotNet arguments]
#
# Run from the repository root. Vixen is read, never written: every project,
# Vixen's included, builds into tools/oracle-bench/artifacts.
set -eu

if [ $# -lt 2 ] || [ "$1" != "--vixen" ]; then
    echo "usage: tools/oracle-bench/run.sh --vixen PATH [BenchmarkDotNet arguments]" >&2
    exit 2
fi

vixen=$(cd "$2" && pwd)
shift 2
here=$(cd "$(dirname "$0")" && pwd)

dotnet run --project "$here/OracleBench.csproj" --artifacts-path "$here/artifacts" -c Release -p:Vixen="$vixen" -- --filter "*" --artifacts "$here/artifacts/results" "$@"
