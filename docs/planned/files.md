# Files and who provides them: what is left

What a `FortranIO` and its providers do not do yet. One of the parts of what
is planned, which [`PLANNED.md`](../../PLANNED.md) lists; what is built of
the same is in [`docs/design`](../design).

## What a `FortranIO` and its providers do not do yet

Built: one `FortranIO` that says how each file is treated, by rules,
over providers that only give bytes. The design has it, from *A file
name goes to the provider a rule names, and a stream can be given a
name* on. Left, each built when a host wants it:

- **The hosting package's two calls.** `AddFortranIO` registers a
  `FortranIO` as its options say, and `AddSharedFortranIO` the same with
  `IsSynchronized` set. A context is never shared, and is a host's to
  register for a scope or for each use. A container that disposes the
  `FortranIO` it made gives back the memory of what it keeps, where a
  finalizer does today. With the hosting package, when it is begun.
- **A provider that refuses every file**, for a rule that keeps a
  program from some files, and for a host's tests of what fails. Four
  calls.
- **An array of numbers or native memory mounted as a file.** `Mount`
  takes a `Memory<byte>`, which a host's `MemoryManager<byte>` can make
  of either; whether the runtime gives such a manager, or mounts a block
  of a heap and an address as they are, is an entry of `TODO.md`.
- **A name that says where to connect**, `tcp://host:port`: a provider
  of its own, and a change to how rules read a name, since a pattern
  takes `/` for a folder's. The platform's `Uri` reads such a name as
  it stands.
- **What the things are called** is open still: a provider or a source,
  the options or the settings.
