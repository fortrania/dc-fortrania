#!/bin/bash
# Takes one test of a corpus through the whole chain and prints one line:
#   name <TAB> stage <TAB> seconds of the reference's run <TAB> seconds of
#   the translation's run, or - where it did not come to run <TAB> detail
# The stage is how far it came: link, patch (a patch of ours no longer fits
# the test), ref (the reference compiler could not build it), translate,
# build, run, differs, or one of three that say it wrote what it should:
#   same      what the reference compiler's program writes, the lines that
#             give the date and the time apart
#   alike     the reference does not write the same twice; where it does,
#             the translation writes that, and the rest is of the same shape
#   unstable  the reference's two runs cannot be set beside each other, and
#             the translation ran to its end
#
# Usage: one.sh <test folder's name>
# It reads from the environment:
#   CORPUS    the corpus, a folder for each library and each test
#   PATCHES   the folder of patches for the corpus, beside this script's
#             own patches folder; none unless set
#   WORK      where a folder is made for the test; nothing of it is kept
#   CLI       the command that runs the translator
#   RUNTIME   the runtime's assembly, built in Release
#   NUMERICS  the kernel's assembly, which the runtime refers to
#   TIMEOUT   the seconds a program may run, 180 unless set: three times
#             what the slowest reference takes on the host's machines
#   REFERENCE_FLAGS  more options for the reference compiler, after those
#             given it below; none unless set
#   TAGS      the file of tags beside this script, for the tag times; none
#             unless set
here=$(cd "$(dirname "$0")" && pwd)
: "${CORPUS:?}" "${WORK:?}" "${CLI:?}" "${RUNTIME:?}" "${NUMERICS:?}"
TIMEOUT=${TIMEOUT:-180}

name=$1
dir=$CORPUS/$name
w=$WORK/$name
rm -rf "${w:?}"; mkdir -p "$w/ours" "$w/ref" "$w/src"
seconds=0
ours=-

say() { printf '%s\t%s\t%s\t%s\t%s\n' "$name" "$1" "$seconds" "$ours" "$(printf '%s' "$2" | tr '\t\r\n' '   ' | cut -c1-200)"; exit 0; }

# A path as a program of the system wants it, where the shell's differs.
native() { if command -v cygpath > /dev/null 2>&1; then cygpath -m "$1"; else printf '%s' "$1"; fi; }

# A copy of the test and of the libraries its script links, which the
# patches of this repository for the test are applied to: what a run here
# needs of a program and its author did not write, a seed for its random
# numbers first of all. The corpus itself is never changed.
perl "$here/link.pl" "$CORPUS" "$name" "$w/src" > "$w/libs.txt" 2> "$w/link.err" \
  || say link "$(head -n 2 "$w/link.err")"
mkdir -p "$w/corpus"
for part in "$name" $(cat "$w/libs.txt"); do [ -d "$w/corpus/$part" ] || cp -r "$CORPUS/$part" "$w/corpus/"; done
patched=
if [ -n "${PATCHES:-}" ]; then
  for patch in "$here/patches/$PATCHES/$name".*.patch; do
    [ -f "$patch" ] || continue
    (cd "$w/corpus" && git apply -p1 "$patch" > "$w/patch.err" 2>&1) || say patch "$(basename "$patch"): $(head -n 1 "$w/patch.err")"
    what=$(basename "$patch" .patch); patched="$patched ${what#"$name".}"
  done
fi
dir=$w/corpus/$name
[ -n "$patched" ] && note="; patched:$patched" || note=

# The sources both compilers get: the test program, and what it reaches of
# the libraries its script links (link.pl). Each program runs in a copy of
# the test's folder, since some read files beside them.
perl "$here/link.pl" "$w/corpus" "$name" "$w/src" > "$w/libs.txt" 2> "$w/link.err" \
  || say link "$(head -n 2 "$w/link.err")"
cp "$dir"/* "$w/ref/" 2>/dev/null
(cd "$w/ref" && gfortran -w -fallow-argument-mismatch -ffrontend-optimize -finline-matmul-limit=2147483647 ${REFERENCE_FLAGS:-} -o ref.exe "$w/src/linked.f90" "$w/src/prb.f90" > compile.txt 2>&1) \
  || say ref "$(grep -m2 -E 'Error|undefined|multiple' "$w/ref/compile.txt")"
started=$(date +%s)
(cd "$w/ref" && timeout "$TIMEOUT" ./ref.exe < /dev/null > ../ref.txt 2> ../ref.err)
refstatus=$?
seconds=$(( $(date +%s) - started ))
[ $refstatus -eq 124 ] && say ref "the reference's program ran longer than ${TIMEOUT}s"

# A second run, in a folder of its own, to see whether the reference writes
# the same twice.
mkdir -p "$w/ref2"; cp "$dir"/* "$w/ref2/" 2>/dev/null
(cd "$w/ref2" && timeout "$TIMEOUT" ../ref/ref.exe < /dev/null > ../ref2.txt 2> /dev/null)

# The translation, with a host written for it, built with a project of this
# script's that refers to the runtime as it was built.
p=$w/p
mkdir -p "$p"
printf '{ "output": "out", "sources": [ { "name": "Lib", "files": [ { "paths": [ "%s", "%s" ] } ] } ] }\n' \
  "$(native "$w/src/linked.f90")" "$(native "$w/src/prb.f90")" > "$p/p.fortrania.json"
(cd "$p" && timeout 300 $CLI translate csharp p.fortrania.json --name Prog --scaffold < /dev/null > translate.txt 2>&1)
if grep -q "error" "$p/translate.txt" || [ ! -f "$p/Program.cs" ]; then
  say translate "$(grep -m1 "error" "$p/translate.txt" | sed -E 's/^.*error: //')"
fi
perl "$here/strict.pl" "$p/Program.cs" || say translate "the host could not be set to strict arithmetic"
cat > "$p/Prog.csproj" <<PROJECT
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <RootNamespace>Prog</RootNamespace>
    <Nullable>enable</Nullable>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <NoWarn>\$(NoWarn);CS0162;CS0164;CS0168;CS0219;CS1591</NoWarn>
    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
    <EnableNETAnalyzers>false</EnableNETAnalyzers>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="Fortrania.Runtime"><HintPath>$(native "$RUNTIME")</HintPath></Reference>
    <Reference Include="Dracocephalum.Numerics"><HintPath>$(native "$NUMERICS")</HintPath></Reference>
  </ItemGroup>
</Project>
PROJECT
(cd "$p" && dotnet build -c Release --nologo -v:q -o bin > build.txt 2>&1) \
  || say build "$(grep -m1 -E ' error ' "$p/build.txt" | sed -E 's/^.*error //')"

cp "$dir"/* "$w/ours/" 2>/dev/null
started=$(date +%s)
(cd "$w/ours" && FORTRANIA_EnableFusedArithmetic=0 timeout "$TIMEOUT" dotnet "$p/bin/Prog.dll" < /dev/null > ../ours.txt 2> ../ours.err)
status=$?
ours=$(( $(date +%s) - started ))
[ $status -eq 124 ] && say run "ran longer than ${TIMEOUT}s; the reference's took ${seconds}s"

# The comparison, without the lines that give a time of day.
strip() { grep -aEv '[0-9]{1,2}:[0-9]{2}:[0-9]{2}' "$1" | tr -d '\r'; }
strip "$w/ref.txt" > "$w/ref.cmp"; strip "$w/ref2.txt" > "$w/ref2.cmp"; strip "$w/ours.txt" > "$w/ours.cmp"
# A test tagged as printing what it measured is compared so whether or not
# the reference happened to write the same twice.
times=
if [ -n "${TAGS:-}" ] && awk -F'\t' -v n="$name" '$1 == n && $2 == "times" { found = 1 } END { exit !found }' "$here/$TAGS"; then times=--times; fi
if [ -n "$times" ] || ! cmp -s "$w/ref.cmp" "$w/ref2.cmp"; then
  [ $status -ne 0 ] && [ $refstatus -eq 0 ] && say run "exit $status after $(wc -l < "$w/ours.cmp") lines: $(grep -m1 -E 'Exception|error' "$w/ours.err")"
  found=$(perl "$here/compare.pl" $times "$w/ref.cmp" "$w/ref2.cmp" "$w/ours.cmp")
  say "${found%%$'\t'*}" "${found#*$'\t'}$note"
fi
if cmp -s "$w/ref.cmp" "$w/ours.cmp"; then
  [ $status -ne 0 ] && [ $refstatus -eq 0 ] && say run "exit $status, output as the reference: $(head -c 150 "$w/ours.err")"
  say same "$(wc -l < "$w/ref.cmp") lines$note"
fi
n=$(diff "$w/ref.cmp" "$w/ours.cmp" | grep -c '^[<>]')
first=$(diff "$w/ref.cmp" "$w/ours.cmp" | grep -m2 '^[<>]' | tr '\n' '|')
[ $status -ne 0 ] && say run "exit $status after $(wc -l < "$w/ours.cmp") lines: $(grep -m1 -E 'Exception|error' "$w/ours.err")"
say differs "$n lines; $first$note"
