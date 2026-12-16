# tools

What builds, tests or measures the rest. Nothing here is published, so a
component here may refer to one under `libraries/` as a project, and
measures or checks it as it is in the tree.

| Component | Purpose | Status |
|---|---|---|
| [`big-endian`](big-endian/README.md) | runs the reference compiler's probes and the runtime's tests on an emulated machine of the other byte order, run by hand | spike |
| [`benchmarks`](benchmarks/README.md) | measures the runtime and the forms the translator could emit, before a change made for speed | active |
| [`conformance`](conformance/README.md) | sets a translation of a suite of programs against a reference compiler's builds of them, run by hand | active |

Each component has its own solution and `README.md`, but for `big-endian`,
a spike whose one project the workflow that runs it builds. To add one, follow
`agentics/rules/coding/csharp/csharp-new-project.md` (or `/new` in Claude Code)
— it appends the row here.
