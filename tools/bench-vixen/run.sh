#!/bin/sh
# Times Vixen's C# on the inputs of benches/ with BenchmarkDotNet, for the
# Sable benchmarks to be held to on the same machine (#44, #51):
#
#     tools/bench-vixen/run.sh --vixen ~/Projects/Vixen [--csv FILE] [--machine NAME] [BenchmarkDotNet arguments]
#
# It writes the CSV Compare.sb reads (by default target/bench-vixen/vixen.csv:
# benchmark, median_ns, allocated_bytes, check, machine, vixen_commit) and refuses
# a Vixen checkout with changes under Core/ or Editor/. With --checks nothing is
# timed: the CSV has what each benchmark returned, benchmark and check, of one class
# with --only CLASS. Without a --filter it runs every
# benchmark, and one that measures nothing fails and leaves the CSV alone. It
# warns where the checkout is not at vixen.commit. Run from the repository root. Vixen is read, never written:
# every project, Vixen's included, builds into tools/bench-vixen/artifacts.
set -eu

if [ $# -lt 2 ] || [ "$1" != "--vixen" ]; then
    echo "usage: tools/bench-vixen/run.sh --vixen PATH [--csv FILE] [--machine NAME] [BenchmarkDotNet arguments]" >&2
    exit 2
fi

vixen=$(cd "$2" && pwd)
shift 2
here=$(cd "$(dirname "$0")" && pwd)
csv="target/bench-vixen/vixen.csv"
machine="$(uname -s)-$(uname -m)"
filter="--filter *"

while [ $# -gt 0 ]; do
    case "$1" in
        --csv) csv="$2"; shift 2 ;;
        --machine) machine="$2"; shift 2 ;;
        *) break ;;
    esac
done

case " $* " in
    *" --filter "*) filter="" ;;
esac

# shellcheck disable=SC2086 # the default filter is two words, and its star is BenchmarkDotNet's.
set -f
dotnet run --project "$here/BenchVixen.csproj" --artifacts-path "$here/artifacts" -c Release -p:Vixen="$vixen" -- \
    --vixen "$vixen" --csv "$csv" --machine "$machine" --expected "$(cat "$here/vixen.commit")" --artifacts "$here/artifacts/results" $filter "$@"
