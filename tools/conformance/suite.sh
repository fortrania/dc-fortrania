#!/bin/sh
# Runs a suite that is kept in a repository of its own: copies a checkout
# of it, applies this repository's patches for it to the copy, and gives
# the copy to the tool. The checkout itself is never changed.
#
#   sh tools/conformance/suite.sh <checkout> <work> [what the tool takes]
#
#   <checkout>  a checkout of the suite's repository
#   <work>      a folder everything is made under; it is emptied first
#
# It reads from the environment:
#   PATCHES  the folder of patches for the suite, under the folder patches
#            beside this script; none are applied unless it is set
#   PATTERN  the files that are programs, *.FOR unless set
#   TOOL     the command that runs the tool; unless set, the project
#            beside this script is run as it is built
# It ends with what the tool ends with, and with 1 where a patch does not
# fit the suite any more.
set -eu
here=$(cd "$(dirname "$0")" && pwd)
checkout=${1:?a checkout of the suite}; work=${2:?a folder to work under}; shift 2
rm -rf "${work:?}"; mkdir -p "$work/suite"

# The suite's files, without the checkout's own folder of git.
(cd "$checkout" && tar -cf - --exclude=.git .) | (cd "$work/suite" && tar -xf -)

if [ -n "${PATCHES:-}" ]; then
  for patch in "$here/patches/$PATCHES"/*.patch; do
    [ -f "$patch" ] || continue
    (cd "$work/suite" && git apply -p1 "$patch") || { echo "$(basename "$patch") does not fit the suite." >&2; exit 1; }
    echo "Applied $(basename "$patch")."
  done
fi

${TOOL:-dotnet run --project "$here/src/Fortrania.Conformance" -c Release --} \
  suite --sources "$work/suite" --pattern "${PATTERN:-*.FOR}" --work "$work/run" "$@"
