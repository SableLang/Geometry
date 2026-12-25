#!/bin/sh
# Regenerates tests/data (committed) and tools/oracle/data (the large shape
# sweep, not committed) from an unmodified Vixen checkout (#12):
#
#     tools/oracle/export.sh --vixen ~/Projects/Vixen
#
# Works from any directory: what it writes is beside it. Vixen is read, never written: every project,
# Vixen's included, builds into tools/oracle/artifacts.
set -eu

vixen=""
while [ $# -gt 0 ]; do
    case "$1" in
        --vixen)
            if [ $# -lt 2 ]; then
                echo "usage: tools/oracle/export.sh --vixen PATH" >&2
                exit 2
            fi
            vixen="$2"; shift 2 ;;
        *) echo "usage: tools/oracle/export.sh --vixen PATH" >&2; exit 2 ;;
    esac
done

if [ -z "$vixen" ]; then
    echo "usage: tools/oracle/export.sh --vixen PATH" >&2
    exit 2
fi

vixen=$(cd "$vixen" && pwd)
here=$(cd "$(dirname "$0")" && pwd)
root=$(cd "$here/../.." && pwd)

dotnet run --project "$here/Oracle.csproj" --artifacts-path "$here/artifacts" -c Release -p:Vixen="$vixen" -- --vixen "$vixen" --out "$root/tests/data" --large "$here/data"
