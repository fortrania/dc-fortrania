#!/bin/bash
# Takes the tests of a corpus through one.sh, several at a time, and writes
# a line for each to results.tsv in the work folder, sorted by name.
#
# Usage: all.sh <set> [<part> <parts>]
#   set     quick: the tests no tag keeps out; full: those tagged slow too
#   part    which part of the tests this run takes, counted from nothing,
#           of how many parts: the tests are dealt round, so that parts run
#           on machines of their own take about as long as each other
# The tags are in a file beside this script, named for the corpus by TAGS:
# a line for a test, with its tag and why, and a line more for each tag
# more that a test has. A test tagged skip or
# needs-input is in no set; one tagged times prints what it measured, and
# is compared by the shape of its lines (one.sh).
# It reads from the environment what one.sh reads, PATCHES among it, and
# TAGS, and JOBS, how
# many tests run at a time, which is the machine's processors unless set.
here=$(cd "$(dirname "$0")" && pwd)
: "${CORPUS:?}" "${WORK:?}" "${TAGS:?}"
set=${1:-quick}; part=${2:-0}; parts=${3:-1}
JOBS=${JOBS:-$(getconf _NPROCESSORS_ONLN 2> /dev/null || echo 2)}
mkdir -p "$WORK"

tags() { awk -F'\t' -v n="$1" '$1 == n { printf " %s ", $2 }' "$here/$TAGS"; }

for d in "$CORPUS"/*_test/; do
  n=$(basename "$d")
  [ -f "$d/$n.f90" ] || continue
  case "$(tags "$n")" in
    *" skip "*|*" needs-input "*) continue ;;
    *" slow "*) [ "$set" = full ] || continue ;;
  esac
  echo "$n"
done | awk -v part="$part" -v parts="$parts" 'NR % parts == part' > "$WORK/names.txt"

xargs -P "$JOBS" -n 1 bash "$here/one.sh" < "$WORK/names.txt" > "$WORK/results.part" 2> "$WORK/all.err"
sort "$WORK/results.part" > "$WORK/results.tsv"; rm -f "$WORK/results.part"
cut -f2 "$WORK/results.tsv" | sort | uniq -c | sort -rn
