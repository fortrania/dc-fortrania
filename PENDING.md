# Pending

Approaches that are decided and not built yet. Each says how something
will be done and why, so that whoever builds it does not have to decide
again. They are in [`docs/pending`](docs/pending), one file an area, under
the names the parts of the design have in [`docs/design`](docs/design);
this page says what each file holds. The types and assemblies named there
do not exist until they are built; the names are the ones the code is to
use.

## How it is kept

- **What is built moves.** When a section is built, its reasoning moves
  to the file of the same name in `docs/design`, in the same change, and
  the section is deleted from `docs/pending`.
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
| [`emitted-code.md`](docs/pending/emitted-code.md) | A tree between the analysis and the writers, what could be written more simply, a checked build, measurements still to make |
| [`language-77.md`](docs/pending/language-77.md) | What of FORTRAN 77 is not handled yet |
| [`language-90.md`](docs/pending/language-90.md) | The designs Fortran 90 is built from: arrays, free form and modules, and what the libraries still need |
| [`memory.md`](docs/pending/memory.md) | Saved state, the heap, common blocks, the arena of frames, local buffers, storage of two gigabytes or more |
| [`runtime.md`](docs/pending/runtime.md) | A library and its context, a pool of contexts, a setting for each variance, settings by platform |
| [`input-output.md`](docs/pending/input-output.md) | The input and output still to build, and numbers as text without a string for each |
| [`files.md`](docs/pending/files.md) | What a `FortranIO` and its providers do not do yet |
| [`translation.md`](docs/pending/translation.md) | What the settings do not do yet, what a translation reports, the translator's own speed and shape |
| [`tooling.md`](docs/pending/tooling.md) | What the command does not do yet, translating as a step of the build, conformance |
| [`product.md`](docs/pending/product.md) | What comes with publishing and after: variants of a library, messages in other languages, other back ends, a managed layer |
