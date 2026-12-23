# Design

Why Fortrania is shaped as it is. The decisions are in
[`docs/design`](docs/design), one file an area, each decision under a
heading that states it; this page says how the whole works, in a few
lines, and what each of those files holds. What is planned and not built
is in [`PLANNED.md`](PLANNED.md).

## In short

- **A translation reads FORTRAN and writes C# source that reads as the
  FORTRAN does.** A library is one class and a program unit one file of
  it; names, comments and the order of statements are kept.
- **Every argument is an address, and nothing an address reaches moves.**
  What a program holds is native memory the runtime hands out, never an
  object of the collector, so the storage a program shares, by `COMMON`
  or `EQUIVALENCE` or by passing an element as an array, is laid out as
  the language says.
- **A program's state belongs to a context.** What units keep between
  calls, common blocks and open files are a context's, so one process
  holds as many programs as it has contexts, and a translated library
  never ends its host: `STOP` and a failure are exceptions.
- **The aim is what the reference compiler's program does, to the last
  digit it prints.** Where the runtime knowingly does otherwise,
  [`VARIANCES.md`](VARIANCES.md) says so.
- **A later form of the language is first written as the earlier one it
  stands for**, a statement over arrays as loops, `SELECT CASE` as a
  block `IF`, before anything else looks at the unit, so that most of
  the translator knows FORTRAN 77 alone.
- **A choice made for speed is measured first**, and the measurement
  stands beside the choice.

## The parts

| File | What it holds |
|---|---|
| [`source.md`](docs/design/source.md) | How a file of source becomes statements: the lexer, Hollerith constants, how lines end, free form, the conditions of the C preprocessor |
| [`analysis.md`](docs/design/analysis.md) | What a name means in a program unit, and what one unit, and one project, knows of another |
| [`emitted-code.md`](docs/design/emitted-code.md) | The shape of the code that is written, and the choices made for its speed |
| [`language-77.md`](docs/design/language-77.md) | How each construct of FORTRAN 77 is written |
| [`language-90.md`](docs/design/language-90.md) | How each construct of Fortran 90 is written |
| [`memory.md`](docs/design/memory.md) | What is kept between calls, common blocks, the working buffers of a call, the stack and the heap |
| [`runtime.md`](docs/design/runtime.md) | Libraries and contexts, options, what is thrown, threads, what the context supplies |
| [`optimization.md`](docs/design/optimization.md) | The runtime's kernel, which works over many elements at once with the textbook's bits: what of it is built |
| [`fused-arithmetic.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/fused-arithmetic.md) | What the kernel does under fused arithmetic: a product and its sum rounded once, the levels, and the order each gives a sum |
| [`input-output.md`](docs/design/input-output.md) | The statements of input and output, formats, numbers as text, records, the console |
| [`files.md`](docs/design/files.md) | Providers and rules, connections, who else may have a file |
| [`files-in-memory.md`](docs/design/files-in-memory.md) | Snapshots, what a program may do to a file on disk, copy on write, files a host mounts, streams |
| [`translation.md`](docs/design/translation.md) | Settings files, sources, a routine for each platform, projects, plugins |
| [`tooling.md`](docs/design/tooling.md) | The command, the build package, versions and pipelines, the tools |

## How it is written and cited

- **A decision is a heading that states it**, and what follows says why,
  what was measured and what was not taken.
- **Another document cites a decision by a link to its heading.** A test
  follows every such link.
- **A file stays short enough to be read in one piece.** One that grows
  past that is parted by what it is about.
