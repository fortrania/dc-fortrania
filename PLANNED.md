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

- **What is built moves** to the file of the same name in `docs/design`,
  in the change that builds it: [`AGENTS.md`](AGENTS.md), [*The
  documents, and how to read and change them*][].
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
| [`emitted-code.md`](docs/planned/emitted-code.md) | A tree between the analysis and the writers, what could be written more simply, a checked build, a format read once, measurements still to make, a variable off its alignment |
| [`language-77.md`](docs/planned/language-77.md) | What of FORTRAN 77 is not handled yet |
| [`language-90.md`](docs/planned/language-90.md) | The designs Fortran 90 is built from: arrays, free form, modules and the C preprocessor, and what the libraries still need |
| [`memory.md`](docs/planned/memory.md) | Saved state, the heap, common blocks, the arena of frames, local buffers, storage of two gigabytes or more |
| [`runtime.md`](docs/planned/runtime.md) | A library and its context, a pool of contexts, a setting for each variance, the functions of the language as the library's own, the flags of the IEEE modules, what is left of a statement as a value the method holds, the frames in a call scope and a call that comes back in from a handler, settings by platform |
| [`optimization.md`](docs/planned/optimization.md) | What compilers do for speed, measured against the translation, and what of it is to be done: the two kinds of arithmetic and the rule between them, what chooses one, what was measured, and the plans by what they change |
| [`planner.md`](docs/planned/planner.md) | What a context is to say of how the kernel works for it: threads and memory, which kernel, and the translator's part |
| [`unexplained.md`](docs/planned/unexplained.md) | What was measured and not understood: what was seen, what was ruled out, the best guess, and what would settle it; empty since the kernel's entries went to its repository |
| [`input-output.md`](docs/planned/input-output.md) | The input and output still to build, what is left of what was decided, and what a statement still allocates |
| [`files.md`](docs/planned/files.md) | What a `FortranIO` and its providers do not do yet |
| [`translation.md`](docs/planned/translation.md) | What the settings do not do yet, which Fortran a source is written in, how wide its default integer is, what a translation reports, the translator's own speed and shape |
| [`tooling.md`](docs/planned/tooling.md) | What the command does not do yet, translating as a step of the build, FORTRAN written beside C# and called from it, conformance |
| [`product.md`](docs/planned/product.md) | What comes with publishing and after: variants of a library, messages in other languages, other back ends, a managed layer |

[*The documents, and how to read and change them*]: AGENTS.md#the-documents-and-how-to-read-and-change-them
