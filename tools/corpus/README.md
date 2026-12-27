# corpus

Takes a corpus of real programs through the translator and sets what each
writes against what the reference compiler's build of it writes.

| | |
|---|---|
| Category | `tools/` |
| Kind | scripts |
| Solution | none: POSIX `sh` and `perl`, with the translator and the runtime as they are built in the tree |
| Projects | none |

## What it does

`one.sh` takes one test of a corpus through the whole chain: it links the
test with the libraries it uses, applies this repository's patches for it
to a copy, builds and runs that copy with the reference compiler, twice,
translates it, builds the translation, runs it, and compares what the two
print. It prints one line: the test, the stage it came to, how many
seconds each program ran, and a detail. `all.sh` takes a set of the tests
through it, several at a time, and `summary.pl` makes a page of the
lines.

[`docs/design/tooling.md`](../../docs/design/tooling.md), [*A corpus of
real programs is run on the host's machines*][], has the stages, the
tags, the patches and why each is as it is.

## Run it

On the host it is the workflow `corpus.yml`, started by hand, which
checks the corpus out and deals its tests to several machines. Here, one
test, from the root of the repository, with a checkout of the corpus and
the translator and the runtime built in Release:

    CORPUS=<checkout> WORK=<folder> TAGS=burkardt.tags.tsv PATCHES=burkardt-fortran \
      CLI="dotnet <the command's assembly>" RUNTIME=<the runtime's assembly> \
      NUMERICS=<the kernel's assembly> bash tools/corpus/one.sh <test>

The heading of each script says what it reads from the environment and
what it prints. It needs the reference compiler, gfortran, on the path.

## Configuration

- **`burkardt.tags.tsv`**: the tests of a corpus that are slow, left out,
  or print what they measured, a line for each tag with why.
- **`patches/<corpus>/`**: what a run needs of a program and its author
  did not write, each a unified diff with its reason in its first lines.
  They are under the MIT license and not this repository's: `LICENSE`
  there, and `NOTICE` at the root.

## Notes

- **The corpus is another repository**, a saved copy of its author's
  programs as published, and is never changed by a run: a copy of a test
  is patched, built and run.
- **The reference compiler's builds are not optimized**, and the
  translation runs with strict arithmetic, so that the two can be set
  beside each other digit for digit.

[*A corpus of real programs is run on the host's machines*]: ../../docs/design/tooling.md#a-corpus-of-real-programs-is-run-on-the-hosts-machines
