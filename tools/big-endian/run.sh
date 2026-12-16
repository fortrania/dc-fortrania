#!/bin/sh
# Builds each probe with gfortran and runs it, writing what each prints on
# standard output. The same lines from a machine of either byte order,
# side by side, are what the probes are for.
set -eu

here=$(cd "$(dirname "$0")" && pwd)
work=$(mktemp -d)
trap 'rm -rf "${work:?}"' EXIT

for probe in "$here"/probes/*.f "$here"/probes/*.f90; do
  name=$(basename "$probe")
  name=${name%.*}
  gfortran -std=legacy -O0 -o "$work/$name" "$probe"
  (cd "$work" && "./$name")
done
