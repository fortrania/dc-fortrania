# tools

What builds, tests or measures the rest. Nothing here is published, so a
component here may refer to one under `libraries/` as a project, and
measures or checks it as it is in the tree.

| Component | Purpose | Status |
|---|---|---|
| [`trials`](trials/README.md) | measures the runtime and the forms the translator could emit, before a change made for speed | active |
| [`conformance`](conformance/README.md) | sets a translation of a suite of programs against a reference compiler's builds of them, run by hand | active |
| [`corpus`](corpus/README.md) | takes a corpus of real programs through the translator and sets what each writes against a reference compiler's build of it, run by hand | active |

Each component has its own solution and `README.md`. To add one, follow
`agentics/rules/coding/csharp/csharp-new-project.md` (or `/new` in Claude Code)
— it appends the row here.
