# The command, the build and the tools: what is planned

What the command does not do yet, translating as a step of the build, and
what is left of conformance. One of the parts of what is planned, which
[`PLANNED.md`](../../PLANNED.md) lists; what is built of the same is in
[`docs/design`](../design).

## What the command does not do yet

[*The command is `fortrania`, and its first word what to
do*][], has what is built. Left to do:

- **A program that stands alone**, for a machine without .NET installed:
  the command published whole, one file for each system and processor
  it is built for, named `fortrania` as the tool is. It is attached to
  the release on the repository's host, where such files are looked for,
  by the pipeline that releases the packages, from the same commit.
  Other programs of this repository that are worth handing out go the
  same way.
- **More first words than `translate` and `show`.** The command's shape
  leaves room for them; none is planned. Fetching the sources, once thought of as a
  word of its own, is part of translating, by `--fetch`.
- **A word can have other names.** A word typed short is found today
  only where what was typed is its start, so `cs` is `csharp`, and `vb`
  would not be `visualbasic`. Each word is to carry the other names it is
  known by, and one of them typed whole stands for the word:
  - *Whole only.* A name of this kind is never shortened and takes no
    part where a start is looked for, so it makes no start ambiguous that
    was not.
  - *Looked for first*, before a start is, and after the word itself.
  - *The help names them* beside the word they stand for.
  - *For a person at a prompt*, as a start is: a script, a build file and
    a document write the word.
  - *Built with the second target*, since `csharp` has no other name to
    carry. Wanted so far: `msil` and `cil` for `il`, and `vb` for
    `visualbasic`.

## Translating as a step of the build

Built: [*A project translates its FORTRAN as it builds*][], has
the package. Left to do:

- **The translated library's repository committing what it writes.** It
  takes the package, with its settings files beside the project file of
  each project; what the build writes, each project's summary with it, is
  ignored there until the translation is committed.
- **Two settings files that name one download differently are refused**:
  the same variable naming the same folder with another address or hash.
  A run sees both and does not check yet; a build sees only the files of
  one project, so across projects this is a check of the repository's.
- **The runtime as source** can come the same way: the package adds the
  runtime's files to the compilation, as *The runtime can be handed out as
  source* describes.
- **An editor's build of a project's design** runs no translation, and a
  translation that lies outside the project's folder is not seen by the
  editor until a build has written its inventory.
- **FORTRAN files as items of a project, beside its C#.** A project
  translates what a settings file names, and the translation is a
  library of its own that the project holds. Wanted beside it: a file
  of FORTRAN, `.f` and in time `.f90`, named in a C# project as a file
  of C# is, translated when the project is built into the folder the
  build keeps what it makes in, and compiled with the project's own
  code into its one assembly, as a file that describes messages is
  turned into code by the package for those. No settings file for the
  common case, and nothing translated is kept among the sources.
  To be settled when it is taken up: what such files are one library
  of, and its class and namespace; how a file says what a settings
  file says now, its dialect and its conventions; whether projects in
  another language of the platform can take them, which wants the
  translation written in that language or the files compiled apart;
  and what an editor sees of procedures that exist only after a build.

## Conformance against a reference compiler: what is left

Built: `tools/conformance`, which sets a translation of a suite of
programs against the reference compiler's builds of them, and the
validation suite of FORTRAN 77 kept with it. [*The
validation suite of the language prints what the reference compiler's
builds print*][], has the result. Left:

- **A workflow started by hand**, for the systems other than the one it
  was run on, and not one that runs for every change: the tool needs
  the reference compiler and takes minutes.
- **The cases of formats made by the tool**: a command for what scripts
  outside the repository do now, from lists kept in the tool's project,
  with the second compiler beside the first, and a third. More cases
  with it: more values of each type, and every format read as well as
  written.
- **An exact referee**, for results that may differ from the reference
  compiler's by a bit: `language-90.md`, *Arrays: what is still to
  build*, has what it is for.
- **The libraries' own test programs** run as the suite is. The suite
  tests what a compiler must take, one feature at a time, and little of
  what programs do with several at once; the libraries are the other
  half. BLAS and LINPACK were run against the reference compiler's
  builds, by a program that is not kept, and agreed; so did LAPACK's own
  test programs, in all 94 runs its build makes of them, by scripts that
  are not kept either. The others translate and are not run.
- **Small programs of this repository's own, one for a construct**, are
  tests of the emitter today, each with what the reference compiler's
  build printed. They are written as a construct is built, and not as a
  set of their own.

[*A project translates its FORTRAN as it builds*]: ../design/tooling.md#a-project-translates-its-fortran-as-it-builds
[*The command is `fortrania`, and its first word what to do*]: ../design/tooling.md#the-command-is-fortrania-and-its-first-word-what-to-do
[*The validation suite of the language prints what the reference compiler's builds print*]: ../design/tooling.md#the-validation-suite-of-the-language-prints-what-the-reference-compilers-builds-print
