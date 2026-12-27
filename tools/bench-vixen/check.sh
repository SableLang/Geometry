#!/bin/sh
# Holds Compare.sb to its verdicts on small results made here (#314), for a pull
# request to find what breaks it before the nightly does:
#
#     tools/bench-vixen/check.sh
#
# Run from the repository root. No benchmark is run.
set -eu

here=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
failed=0

# sable FILE NAME MEDIAN BYTES CHECK: what 'sable bench --json' writes of one benchmark.
sable_result() {
    printf '{"format": 1, "benchmarks": [{"name": "%s", "check": "%s", "median": %s, "allocatedBytes": %s, "nativeBytes": 0.0}]}\n' "$2" "$5" "$3" "$4" > "$1"
}

# vixen FILE NAME MEDIAN BYTES CHECK: what run.sh writes of one.
vixen_result() {
    printf 'benchmark,median_ns,allocated_bytes,check,machine,vixen_commit\n%s,%s,%s,%s,here,0\n' "$2" "$3" "$4" "$5" > "$1"
}

gap_rows() {
    printf 'benchmark,measure,ratio,issue,reason\n' > "$work/gaps.csv"
    for row in "$@"; do
        printf '%s\n' "$row" >> "$work/gaps.csv"
    done
}

# expect NAME STATUS TEXT [ARGUMENT...]: how the comparison ends, and what it says.
expect() {
    name=$1; status=$2; text=$3
    shift 3
    got=0
    "$work/compare" "$work/sable.json" "$work/vixen.csv" "$work/gaps.csv" "$@" > "$work/out" 2>&1 || got=$?
    if [ "$got" != "$status" ] || ! grep -qF -- "$text" "$work/out"; then
        echo "check: $name: ended with $got, not $status, or without '$text':"
        cat "$work/out"
        failed=1
    fi
}

sable build "$here/Compare.sb" -o "$work/compare"

sable_result "$work/sable.json" 'M.f(\"x\")' 100000.0 2048.0 'faces 7'
vixen_result "$work/vixen.csv" f/x 100000 2048 7
gap_rows
expect "a pair that is within" 0 "| within |"

gap_rows "f/x,time,2,#1,slow once"
expect "a row that excused nothing" 0 "a row that excused nothing"
gap_rows "gone/y,time,2,#1,renamed"
expect "a row of no benchmark" 1 "a row of no benchmark"
gap_rows "f/x,tiem,2,#1,misspelt"
expect "a row of another measure" 2 "has the measure 'tiem'"
gap_rows "f/x,time,2,,no issue"
expect "a row without an issue" 2 "has no issue"

gap_rows
vixen_result "$work/vixen.csv" f/x 100000 2048 8
expect "a pair that did other work" 1 "other work: 'faces 7', the C# '8'"
gap_rows "f/x,check,,#1,by decision"
expect "other work by decision" 0 "other work, #1"

gap_rows
vixen_result "$work/vixen.csv" g/x 100000 2048 7
expect "a benchmark on one side" 1 "no C# counterpart"

vixen_result "$work/vixen.csv" f/x 100000 1024 7
expect "a miss of memory" 1 "**memory over**"
gap_rows "f/x,memory,2,#1,known"
expect "a known miss of memory" 0 "memory over, #1"
printf '2\n3\n' > "$work/open.txt"
expect "a row whose issue is closed" 0 "#1 is not open" "$work/open.txt"
gap_rows "f/x,memory,1.5,#1,known smaller"
expect "a miss over its row" 1 "**memory over its 1.50 of #1**"

gap_rows
vixen_result "$work/vixen.csv" f/x 50000 2048 7
expect "a miss of time" 1 "**time over**" --over "$work/over.txt"
if [ "$(cat "$work/over.txt")" != "M.f" ]; then
    echo "check: the benchmarks to run again are '$(cat "$work/over.txt")', not 'M.f'"
    failed=1
fi

mkdir "$work/again"
sable_result "$work/again/1.json" 'M.f(\"x\")' 50000.0 2048.0 'faces 7'
vixen_result "$work/again/1.csv" f/x 50000 2048 7
expect "a miss of time that was one run's" 0 "time over once, 1.00 when run again" --again "$work/again"
sable_result "$work/again/1.json" 'M.f(\"x\")' 90000.0 2048.0 'faces 7'
expect "a miss of time that is there again" 1 "**time over, and 1.80 when run again**" --again "$work/again"

printf 'benchmark,median_ns,allocated_bytes,check,machine,vixen_commit\nf/x,NaN,2048,7,here,0\n' > "$work/vixen.csv"
expect "a damaged field" 2 "no number a benchmark can have"

[ "$failed" = 0 ] && echo "check: Compare.sb gives every verdict it should"
exit "$failed"
