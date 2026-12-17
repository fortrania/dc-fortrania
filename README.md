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
| Extensions to FORTRAN 77 in wide use | 4 of 6 | sizes after a type, `DOUBLE COMPLEX`, `INCLUDE` and the procedures compilers add; not tab-form source, nor integers of other sizes |
| Fortran 90 | 46 of 81 | free form, kinds, modules of constants and of procedures, generic names, `SELECT CASE`, statements over arrays and sections, the functions that give one value from an array (`SUM`, `MAXVAL` and their like) and those that give an array (`MATMUL`, `TRANSPOSE`, `RESHAPE`), allocatable arrays of a routine; not derived types, pointers, arguments of assumed shape, optional arguments or variables of a module |
| Fortran 95 | 4 of 9 | `CPU_TIME`, numbers as wide as they need, allocatable arrays given back, `MAXLOC` along a dimension; not `FORALL`, `PURE` or `ELEMENTAL` |
| Fortran 2003 | 2 of 12 | the kinds of `ISO_FORTRAN_ENV`, `ERRMSG=` |
| Fortran 2008 | 0 of 8 | nothing whole yet; arrays of up to fifteen dimensions |
| Fortran 2018 | 0 of 3 | nothing yet |
| Fortran 2023 | 0 of 4 | nothing yet |

### What has been translated, and how it was checked

| What | How much | Held against | Outcome | Checked |
|---|---|---|---|---|
| SPICE Toolkit N0067, in [dc-fortrania-spice](https://github.com/fortrania/dc-fortrania-spice), an unofficial translation | its main library, its support library, its test program and its utility programs: some 2,200 program units | the reference compiler's build of the same sources, by the toolkit's own test program | agrees, family of tests by family | on every change there, by its pipeline |
| LAPACK 3.12.0, with the reference BLAS | what its own build makes by default, which leaves out the 130 routines that want the BLAS of extended precision: 2,097 program units | its own test programs, 18 of them in 94 runs, under the reference compiler without optimization | the same output line for line, but for the times taken; one count of tests differs, by a variable that release reads and never sets | by hand, 2026-12-13 |
| The reference BLAS, as LAPACK 3.12.0 has it | its 155 files of routines, which are part of the line above | LAPACK's test programs, which call it throughout; its own test programs have not been run | as the line above | with the line above |
| The FORTRAN 77 validation suite, version 2.1 | 192 programs | the reference compiler's builds of them | prints what they print | by hand, with [`tools/conformance`](tools/conformance/README.md) |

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
