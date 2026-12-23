# Planned

What is on the radar and not built yet: approaches decided ahead of the
code, which promise that a thing is in view and not that it will be built,
or when. Each says how something will be done and why, so that whoever
builds it does not have to decide again. They are in
[`docs/planned`](docs/planned), one file an area, under the names the
parts of the design have in [`docs/design`](docs/design); this page says
what each file holds. The types and assemblies named there
do not exist until they are built; the names are the ones the code is to
use.

## How it is kept

- **What is built moves.** When a section is built, its reasoning moves
  to the file of the same name in `docs/design`, in the same change, and
  the section is deleted from `docs/planned`.
- **What is merely owed or undecided is not here**, but in
  [`TODO.md`](TODO.md).
- **The order things are to be done in**, and what waits for what, is in
  [`ROADMAP.md`](ROADMAP.md), which links to the sections that hold each
  stage's detail.
- **What of the language is translated today** is in
  [`FEATURES.md`](FEATURES.md), row by row.

## The parts

| File | What is planned there |
|---|---|
| [`emitted-code.md`](docs/planned/emitted-code.md) | A tree between the analysis and the writers, what could be written more simply, a checked build, measurements still to make |
| [`language-77.md`](docs/planned/language-77.md) | What of FORTRAN 77 is not handled yet |
| [`language-90.md`](docs/planned/language-90.md) | The designs Fortran 90 is built from: arrays, free form and modules, and what the libraries still need |
| [`memory.md`](docs/planned/memory.md) | Saved state, the heap, common blocks, the arena of frames, local buffers, storage of two gigabytes or more |
| [`runtime.md`](docs/planned/runtime.md) | A library and its context, a pool of contexts, a setting for each variance, settings by platform |
| [`optimization.md`](docs/planned/optimization.md) | What compilers do for speed, measured against the translation, and what of it is to be done: strict arithmetic, with the textbook's bits, and fused arithmetic, which a program chooses and sets how near it comes; what is still to be measured |
| [`planner.md`](docs/planned/planner.md) | What chooses how a routine of the kernel is worked out on a machine: the topology, the sizes it gives, threads, the plans that say which bits a sum has, static and dynamic, and the file a plan is kept in |
| [`unexplained.md`](docs/planned/unexplained.md) | What was measured and not understood: what was seen, what was ruled out, the best guess, and what would settle it |
| [`benchmarks.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/benchmarks.md) | How the kernel, and later whole programs, are to be timed and checked against others: a driver that runs contenders in turn, a shim around each, cases kept as data, and what is kept and published |
| [`input-output.md`](docs/planned/input-output.md) | The input and output still to build, and numbers as text without a string for each |
| [`files.md`](docs/planned/files.md) | What a `FortranIO` and its providers do not do yet |
| [`translation.md`](docs/planned/translation.md) | What the settings do not do yet, which Fortran a source is written in, what a translation reports, the translator's own speed and shape |
| [`tooling.md`](docs/planned/tooling.md) | What the command does not do yet, translating as a step of the build, FORTRAN written beside C# and called from it, conformance |
| [`product.md`](docs/planned/product.md) | What comes with publishing and after: variants of a library, messages in other languages, other back ends, a managed layer |
