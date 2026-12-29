# Rules of this repository

The rules this repository adds to the toolkit's. The toolkit's live under
`agentics/rules/` and are replaced whole by every sync; these are never
touched by one. A rule is a file beside this index and a row below, in the
same two columns as the root `AGENTS.md` table, with links relative to the
repository root — the sync copies the rows into the guidelines block of the
root `AGENTS.md`, so a rule added here is reachable without editing that file.
`agentics/rules/layout.md`, *The toolkit's rules and the repository's*, is the
rule, and its *Precedence* is the warning: a rule here that disagrees with a
toolkit rule has no referee. To replace one, exclude it in `.agentics.yaml`
and write the replacement; to amend one, say so in the document's first lines
and give the row a trigger of its own. Nothing guarantees an amendment holds
against a toolkit rule that still exists.

| When you are | Read |
|---|---|
| Writing or reviewing code that runs while a translated program computes or reads a file, the runtime and what the translator emits, or choosing between a safe and an unsafe, an allocating and a non-allocating, or a general and a specialised form | [`docs/rules/performance.md`](docs/rules/performance.md) — performance is the first design constraint here; amends the C# coding rules |
| Adding a method to the runtime that takes a number by its value, a function of the language to the translator or the emitter, or a type of number | [`docs/rules/number-types.md`](docs/rules/number-types.md) — whatever takes a whole number of 32 bits and a real takes one of 64 bits too |
| Reading or writing binary data, using hardware intrinsics, writing a test whose expected values depend on the byte order, or touching anything that differs by operating system, processor or byte order | [`docs/rules/portability.md`](docs/rules/portability.md) |
| Adding, naming or starting a check that is not part of the build, or running trials on a hosted machine | [`docs/rules/checks.md`](docs/rules/checks.md) — amends the toolkit's checks on demand: `trials` is a kind here |
