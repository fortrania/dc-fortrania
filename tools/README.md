# tools

What builds, tests or measures the rest. Nothing here is published, so a
component here may refer to one under `libraries/` as a project, and
measures or checks it as it is in the tree.

| Component | Purpose | Status |
|---|---|---|
| [`benchmarks`](benchmarks/README.md) | measures the runtime and the forms the translator could emit, before a change made for speed | active |
| [`benchmarking`](benchmarking/README.md) | sets programs against each other in turn, whatever they are written in, and says how each stands to one of them | active |
| [`conformance`](conformance/README.md) | sets a translation of a suite of programs against a reference compiler's builds of them, run by hand | active |
| [`microkernels`](microkernels/README.md) | writes the runtime's micro-kernels, the innermost routines of its product of matrices, from the shapes the runtime lists | active |

Each component has its own solution and `README.md`. To add one, follow
`agentics/rules/coding/csharp/csharp-new-project.md` (or `/new` in Claude Code)
— it appends the row here.
