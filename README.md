# dc-fortrania

[![CI](https://github.com/fortrania/dc-fortrania/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/fortrania/dc-fortrania/actions/workflows/ci.yml)

![Fortrania](docs/images/readme-banner.png)

*Corrected by Fortuna (proper).*

> Initialized with <https://github.com/dracocephalum/dc-agentics>. The
> choices made, and the toolkit commit, are in
> [`.agentics.yaml`](.agentics.yaml); open items are in [`TODO.md`](TODO.md).

Fortrania: a FORTRAN 77 to C# translator, and the small managed runtime
library the translated code runs on, with no native binaries. It was
written to translate NASA's SPICE Toolkit, which
[dc-fortrania-spice](https://github.com/fortrania/dc-fortrania-spice) does with it, and it
holds nothing of it: whatever is particular to one body of source
is given to it as settings or as a plugin. It is part of the
[Fortrania organization](https://github.com/fortrania), with the libraries
translated with it.

## What it gives

| Piece | Package | What it is for |
|---|---|---|
| The command | `Fortrania.Cli`, a .NET tool | `fortrania translate csharp --name Example example.fortrania.json`, a translation run by hand or by a script |
| The build package | `Fortrania.Build` | a project that references it translates its FORTRAN as it builds, again only when something it was made from changed |
| The runtime | `Fortrania.Runtime` | what translated code calls: the FORTRAN intrinsics, character values, input and output, and a context that holds a program's state |
| The translator | `Fortrania` | the library the command and the build package run, and the contract of a plugin, which takes part in a translation before and after each stage |

A project's settings file names its sources, which may download
themselves from an address and a hash the first time they are needed, and
what to call the output. [`libraries/core/README.md`](libraries/core/README.md)
has how the command and the build package are used, and
[`DESIGN.md`](DESIGN.md), [*What a translation does beyond translating is
a plugin's*][], how a plugin takes part.

## Where it stands

**Not released, and not settled.** It translates the whole of the SPICE
Toolkit's main library, its support library and its test program, as
their projects build, and that translation agrees with a native build of
the same sources, test for test and to the last digit where that was
compared; dc-fortrania-spice is where that is checked. What it does not have yet is
a release: nothing is on nuget.org, the builds of its default branch are
not on a public registry, and what is public of its types is still to be
decided. [`FEATURES.md`](FEATURES.md) says what of each standard of the
language it translates, feature by feature;
[`DESIGN.md`](DESIGN.md) says how it works and why,
[`PLANNED.md`](PLANNED.md) what is planned, [`TODO.md`](TODO.md) what is
open, and [`IDEAS.md`](IDEAS.md) what was only thought of; the order of
what comes before a first release, and of the versions of the language
after it, is in [`ROADMAP.md`](ROADMAP.md).

### How much of the language

The features of each standard that are translated, of those
[`FEATURES.md`](FEATURES.md) lists, where each has a small program that a
test translates. The standards after Fortran 95 are listed there by their
largest features only.

| Standard | Translated | In short |
|---|---|---|
| FORTRAN 66 and before | 2 of 4 | text kept in numbers; not a loop that always runs once, nor a jump back into a loop |
| FORTRAN 77 | 43 of 45 | the language, but for a subroutine with alternate returns passed as an argument and complex arithmetic in a constant |
| Extensions to FORTRAN 77 in wide use | 7 of 9 | sizes after a type, `DOUBLE COMPLEX`, integers of 64 bits, `INCLUDE`, the procedures compilers add and a comma after a control list; not tab-form source, nor integers of 8 and 16 bits |
| Fortran 90 | 56 of 86 | free form, kinds, modules of constants and of procedures, generic names, `SELECT CASE`, statements over arrays and sections, `WHERE`, the functions that give one value from an array (`SUM`, `MAXVAL` and their like) and those that give an array (`MATMUL`, `TRANSPOSE`, `RESHAPE`), allocatable arrays of a routine; not derived types, pointers, arguments of assumed shape, optional arguments or variables of a module |
| Extensions to Fortran 90 in wide use | 2 of 2 | a character constant cut in two with no ampersand where it goes on, and `MAX`, `MIN` and `MOD` of numbers of two kinds |
| Fortran 95 | 5 of 10 | `CPU_TIME`, numbers as wide as they need, allocatable arrays given back, `MAXLOC` along a dimension, `ELSEWHERE` with a mask; not `FORALL`, `PURE` or `ELEMENTAL` |
| Fortran 2003 | 3 of 14 | the kinds of `ISO_FORTRAN_ENV`, `ERRMSG=` |
| Fortran 2008 | 4 of 12 | `G0` editing and a group of a format repeated without limit; arrays of up to fifteen dimensions in part |
| Fortran 2018 | 0 of 3 | nothing yet |
| Fortran 2023 | 0 of 4 | nothing yet |

### What has been translated, and how it was checked

| What | How much | Held against | Outcome | Checked |
|---|---|---|---|---|
| SPICE Toolkit N0067, in [dc-fortrania-spice](https://github.com/fortrania/dc-fortrania-spice), an unofficial translation | its main library, its support library, its test program and its utility programs: some 2,200 program units | the reference compiler's build of the same sources, by the toolkit's own test program | agrees, family of tests by family | on every change there, by its pipeline |
| LAPACK 3.12.0, with the reference BLAS | what its own build makes by default, which leaves out the 130 routines that want the BLAS of extended precision: 2,097 program units | its own test programs, 18 of them in 94 runs, under the reference compiler without optimization | the same output line for line, but for the times taken; one count of tests differs, by a variable that release reads and never sets | by hand, 2026-12-13 |
| The reference BLAS, as LAPACK 3.12.0 has it | its 155 files of routines, which are part of the line above | LAPACK's test programs, which call it throughout; its own test programs have not been run | as the line above | with the line above |
| The FORTRAN 77 validation suite, version 2.1 | 192 programs | the reference compiler's builds of them | prints what they print | by the workflow `conformance.yml`, started by hand, with [`tools/conformance`](tools/conformance/README.md) |

### How fast, and how near

**A translation keeps the order the program wrote, and is made quick
where the result is the same to the bit.** What the translator and the
runtime do for that:

- **What is known as a program is translated is worked out then**:
  constants side by side are joined into one, and a function of a
  constant is its value, `SIN`, `COS`, `GAMMA` and `LOG_GAMMA` among
  them, written with the expression beside it. [*Constants are joined
  when translating*](docs/design/emitted-code.md#constants-are-joined-when-translating).
- **A loop that copies or fills an array is done at once where it is
  long**, and by the loop where it is short.
  [*A loop that copies or fills an array*](docs/design/emitted-code.md#a-loop-that-copies-or-fills-an-array-is-done-at-once-where-it-is-long).
- **The sine and the cosine of one angle are one call**, whose two
  results are the two functions' own.
  [*The sine and the cosine of one angle*](docs/design/emitted-code.md#the-sine-and-the-cosine-of-one-angle-are-worked-out-at-once).
- **A format written in the source is read once**, and a library's
  character constants lie in one block, so that a long method stays
  one the platform's compiler can write well.
  [*A format written in the source*](docs/design/emitted-code.md#a-format-written-in-the-source-is-read-once-for-its-library),
  [*A library keeps its character constants in one block*](docs/design/emitted-code.md#a-library-keeps-its-character-constants-in-one-block).
- **A file on disk is read and written through blocks of 16 KB**,
  which a program may size or leave out.
  [*A disk file has a buffer*](docs/design/files.md#a-disk-file-has-a-buffer-of-16-kb-unless-it-is-given-another-or-none).
- **Text is searched and compared by the platform's own searches**,
  and `MATMUL` is the numerics library's, below.

Measured whole, on the SPICE Toolkit's own test program, a
translation is ahead of the reference compiler's build by the clock
and a little behind it in computation alone. What was last measured,
with the run and the versions it is of, is kept in one place:
[*Benchmarks*](https://github.com/fortrania/dc-fortrania-spice/blob/main/docs/benchmarks.md),
in the repository of that translation.

**Work over many elements at once, and the functions of one number,
are the numerics library's**:
[Dracocephalum.Numerics](https://github.com/dracocephalum/dc-numerics),
a library in a repository of its own that the runtime calls. Its
kernel takes a product of matrices in vectors, at a level of accuracy
a program chooses, with one result on every machine; its sine, cosine,
gamma function and the logarithm of that are rounded correctly. What
was done there, and how it stands beside compilers and tuned
libraries, is in [its
README](https://github.com/dracocephalum/dc-numerics#what-the-kernel-does-and-how-it-stands).
The translator writes no fast loop of its own: it says what of a
program reaches the kernel.

What a program does over many elements, by kind, of the twelve patterns
[`FEATURES.md`, *Optimization*](FEATURES.md#optimization) lists:

| Kind | Built | In short |
|---|---|---|
| A product of matrices | 1 of 1 | `MATMUL`, in strict and in fused arithmetic: blocked for the caches, packed where large, in vectors of 512, 256 or 128 bits, plain loops where very small; four levels of nearness; worked out in the array it is stored to |
| Sums of reals | 0 of 2 | `SUM`, `PRODUCT`, `DOT_PRODUCT`, a norm: to take the orders the product has |
| Each element by itself | 0 of 3 | array expressions, the elemental functions, a polynomial, the loops of the basic linear algebra routines: the same bits in any arithmetic |
| Values moved, masked or picked out | 0 of 3, and 1 in part | a fill and a copy by the platform's; not `TRANSPOSE` in blocks, `WHERE`, `MERGE`, sections with a step |
| Exact results over all elements | 0 of 1 | `MAXVAL`, `MAXLOC`, `COUNT`, `ANY`, sums of integers |
| Text | 1 of 1 | `INDEX`, `SCAN`, `VERIFY`, comparison, `LEN_TRIM`, by the platform's searches |
| Input and output | 1 in part | the bytes of a file of the other byte order turned a record at once; numbers one at a time |

What of a program reaches the kernel, and why, is in
[`docs/design/optimization.md`](docs/design/optimization.md); what
compilers were measured to do, and what is to follow, in
[`docs/planned/optimization.md`](docs/planned/optimization.md).

## What is in here

Each category folder holds independent components, one solution each. The
**map of components lives in each category's `README.md`**; this file is the
map of categories.

| Category | What lives there | Map |
|---|---|---|
| `libraries/` | packages published to NuGet | [`libraries/README.md`](libraries/README.md) |
| `tools/` | what builds, tests or measures the rest, never published | [`tools/README.md`](tools/README.md) |

## Working here

- One solution per component; **no root solution** — build the component you
  are changing.
- Build configuration is inherited from the root by every component.
- Every component has its own `README.md`: what it is, how to run it, how to
  test it.
- `agentics/` and the toolkit's shims under `.claude/skills/` are managed by
  the toolkit and replaced whole by a sync, a shim of the same name included;
  this repository's own rules live in `docs/rules/`.

## Conventions and rules

`AGENTS.md` is the index. The rules under `agentics/rules/` are the toolkit's
standard for code, tests, dependencies, pull requests, and review — for people
as much as for agents — and a sync replaces that folder whole, so an edit
there is lost. The rules this repository adds are under `docs/rules/`, with
their own index there.

## Licence

Apache License 2.0 — see [`LICENSE`](LICENSE). Copyright 2026 Chris Har.

That covers the translator and the runtime. What is translated with them
keeps the terms of its sources: [`DESIGN.md`](DESIGN.md), [*A translation
keeps the terms of its sources*][].

[*A translation keeps the terms of its sources*]: docs/design/translation.md#a-translation-keeps-the-terms-of-its-sources
[*What a translation does beyond translating is a plugin's*]: docs/design/translation.md#what-a-translation-does-beyond-translating-is-a-plugins
