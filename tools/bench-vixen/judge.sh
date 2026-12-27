#!/bin/sh
# Compares a run of the Sable benchmarks with one of Vixen's (Compare.sb), and
# where a time is over runs that benchmark again on both sides, one right after
# the other: a machine others share is slow for minutes at a time, and what is slow
# once is no finding (#305). It ends as the last comparison does.
#
#     tools/bench-vixen/judge.sh --vixen PATH [--machine NAME] DIRECTORY
#
# DIRECTORY has sable.json ('sable bench --json'), vixen.csv (run.sh) and, if a row
# of gaps.csv is to be held to it, open.txt (the open issues, one a line); what is
# run again goes to its again/. The Markdown is on the output, what the benchmarks
# say on the error stream. Run from the repository root.
set -eu

vixen=""
machine="$(uname -s)-$(uname -m)"
while [ $# -gt 1 ]; do
    case "$1" in
        --vixen) vixen="$2"; shift 2 ;;
        --machine) machine="$2"; shift 2 ;;
        *) break ;;
    esac
done

if [ $# != 1 ] || [ -z "$vixen" ]; then
    echo "usage: tools/bench-vixen/judge.sh --vixen PATH [--machine NAME] DIRECTORY" >&2
    exit 2
fi

runs="$1"
here=$(cd "$(dirname "$0")" && pwd)

compare() {
    if [ -f "$runs/open.txt" ]; then
        "$runs/compare" "$runs/sable.json" "$runs/vixen.csv" "$here/gaps.csv" "$runs/open.txt" "$@"
    else
        "$runs/compare" "$runs/sable.json" "$runs/vixen.csv" "$here/gaps.csv" "$@"
    fi
}

sable build "$here/Compare.sb" -o "$runs/compare" >&2
rm -rf "$runs/again" "$runs/over.txt"
status=0
compare --over "$runs/over.txt" > "$runs/first.md" || status=$?
if [ ! -s "$runs/over.txt" ]; then
    cat "$runs/first.md"
    exit "$status"
fi

mkdir "$runs/again"
at=0
while read -r name <&3; do
    at=$((at + 1))
    echo "judge: $name again" >&2
    "$here/run.sh" --vixen "$vixen" --csv "$runs/again/$at.csv" --machine "$machine" --filter "*.${name#*.}*" < /dev/null >&2
    sable bench "$name" --json "$runs/again/$at.json" < /dev/null >&2
done 3< "$runs/over.txt"

compare --again "$runs/again"
