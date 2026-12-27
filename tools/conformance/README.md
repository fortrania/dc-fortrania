# conformance

Sets Fortrania against a reference compiler: translates a suite of
FORTRAN programs, runs the translation beside that compiler's builds, and
says where the two differ.

| | |
|---|---|
| Category | `tools/` |
| Kind | tool |
| Solution | `Fortrania.Conformance.slnx` |
| Projects | `src/Fortrania.Conformance`, `test/Fortrania.Conformance.Tests` |

## What it does

`suite` takes a folder of programs, one main program to a file, named as
the file is. It translates them together as one library with the command,
as a user would, builds that library around a small program that runs the
main program it is named, and builds every program with the reference
compiler too. Each is then run both ways, in a folder of its own, with a
file of its name ending in `.DAT` on the keyboard where the suite has
one, and what the two print is compared line for line, with what they
end with.

It refers to the command and the runtime as projects, so what is checked
is the translator and the runtime as they are in the tree.

## Run it

    dotnet build Fortrania.Conformance.slnx --nologo -v:q
    dotnet test  Fortrania.Conformance.slnx

    dotnet run --project src/Fortrania.Conformance -- suite --sources <folder> --work <folder>

For the validation suite named below, from a checkout of its repository,
`nist-fcvs21` of this organization:

    PATCHES=nist-fcvs21 sh suite.sh <checkout> <folder>

`suite.sh` copies the checkout, applies the patches of the folder
`patches/nist-fcvs21` to the copy, and gives the copy to `suite`; the
checkout is never changed.

`suite` needs the reference compiler, gfortran, on the path, or named
with `--compiler`. The folder given as `--work` is emptied and filled again.
A run of the validation suite named below takes a few minutes.

It ends with 0 where every program printed the same both ways, 1 where
one differed or a step failed, and 2 where the command line could not be
followed.

**It is started by hand, and not by the pipeline that builds every
change**: it takes minutes where that pipeline takes seconds for this
component, its build and its own tests, which start no program. On the
host it is the workflow `conformance.yml`, which checks the suite's
repository out and runs `suite.sh` on it.

## Configuration

None beside the command line, and what `suite.sh` reads from the
environment, which its heading names. A suite is given as a folder.

## Notes

- **The suite it is run on** is the FORTRAN 77 validation suite of the
  United States' standards institute, version 2.1, 192 programs and
  nine files of data, kept as the institute published it in a
  repository of its own, which has where it is from and the institute's
  statement on its use. It is not this repository's work and not under
  its licence.
- **One patch is applied to a copy of it**: forty of its programs have
  a `PROGRAM` line put before a program that has its own, which no
  compiler takes, and the patch takes the two lines put before off each.
  It holds lines of the suite and none of ours.
- **Another copy of that suite is about**, altered so that compilers of
  Fortran 95 take it: one `FORMAT` statement made to conform, and the
  Hollerith strings in `FORMAT` statements written between apostrophes,
  so that it does not test `H` in a format. The tool was first run on
  that one, and both print the same.
- **A program that waits for a keyboard** it was given nothing for is
  stopped after `--timeout` seconds, on either side, and counted as
  differing.
- **What a program writes to its error output is not compared**: the
  two say of a `STOP` what they say in their own words.
