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
  Thought further in [*FORTRAN written beside C#, and called from
  it*](#fortran-written-beside-c-and-called-from-it).

## FORTRAN written beside C#, and called from it

Wanted, and not built: a formula of science written in FORTRAN, in a
file of a C# project, and called from the project's C# as a method of
its own. The package that translates as a project builds is the way in,
[*Translating as a step of the build*](#translating-as-a-step-of-the-build);
what is planned here is what lies between that and FORTRAN being as an
extension of the language. No new language of the platform is planned,
and no kind of project of its own: a project stays a C# project, which
every tool opens.

- **A method a caller of C# would write, beside the one the FORTRAN
  has.** The translated method takes addresses, as the FORTRAN did. A
  plugin of the translator is to write, for a library, a class of
  extension methods on it, `FormulaeExtensions` for `Formulae`, each a
  wrapper of one method of addresses: a value for a scalar the
  procedure only reads, a span for an array, a function's result as its
  own. So `planck(nu, t)` of a file of FORTRAN is
  `formulae.Planck(nu, t)`. What a procedure reads and what it writes,
  the `INTENT` of Fortran 90 says, and where it does not the analysis
  does.
  - **The caller still makes its context and takes the library from
    it**, and calls the method on the library: whose memory, files and
    clock a call uses stays the caller's to say, and nothing is shared
    behind its back.
  - **A procedure passed as an argument stays an address of a method**,
    as the translated method takes it, unless a way to take a delegate
    is found that costs a call nothing.
  - **First for procedures whose arguments are scalars and arrays with
    their intent said.** What falls outside keeps the method of
    addresses alone.
  - **The fuller layer**, for a library with conventions of its own, is
    [`product.md`, *A managed layer made from a
    description*](product.md#a-managed-layer-made-from-a-description).
- **A class that wants no context made comes later, and with the
  library handed to other languages.** Methods that are called with no
  object, on a context the class keeps for each thread, are what a
  caller of C or C++ expects of a library put in place of the FORTRAN
  one, and are planned with that. A caller of C# has objects and is
  given them. What is handed out as objects of the system, COM's, may
  be objects there too.
- **No settings file for the common case.** Every `.f` and `.f90` of
  the project's folder is the project's FORTRAN, one library named for
  the project, in its namespace; a settings file says otherwise where
  one is wanted.
- **An editor sees the procedures when a file is saved.** An editor
  builds a project's design in the background and takes from it what
  the compiler is to be given; the translation is to run there, and
  hand it what it wrote, as the package for files that describe
  messages does. So completion and the help for a call know a
  procedure a moment after its file is saved, not at each key. A
  comment above a procedure is to become the method's documentation,
  so that what its author wrote of the formula is shown where it is
  called.
- **A debugger steps through the FORTRAN.** The C# written is to say,
  line by line, which line of which file of FORTRAN it came from, by
  the `#line` directive of C#: a breakpoint is then set in the FORTRAN,
  a step goes from statement to statement of it, and what a failure
  prints names its lines. The translator knows every statement's line.
- **What the translator refuses is shown where it was written**: its
  errors and warnings in the form a build's are given in, with the file
  and the line, beside the file of them it writes already.
- **FORTRAN calls C# by a procedure it declares.** The FORTRAN declares
  what it wants, by an interface or `EXTERNAL`, as it would a procedure
  of any other file; the translator writes a partial method of that
  shape, with no body; and the C# of the project gives it one, or is
  refused by its own compiler. Each language's tools then check their
  own half, and neither need know the other.
- **Writing FORTRAN is the editors' own to help with**: their
  extensions for the language complete it, find its names and check it,
  whatever compiles the file. Nothing of that kind is planned here.
- **Later, if a save is not soon enough**: the translation run inside
  the C# compiler, by what the platform calls a source generator, which
  wants the translator built for an older standard of the platform and
  able to translate a little at a time. And a writer of the platform's
  own instructions in place of C#, which is planned for other reasons:
  [`product.md`](product.md).

In this order, each of use without the next: the extension methods a
caller would write; files with no settings, seen by an editor on a save;
the debugger's lines and the errors' places; procedures of C# that
FORTRAN declares. The class that wants no context is not of this order:
it comes with the library handed to other languages.

## Conformance against a reference compiler: what is left

Built: `tools/conformance`, which sets a translation of a suite of
programs against the reference compiler's builds of them, and the
validation suite of FORTRAN 77. [*The
validation suite of the language prints what the reference compiler's
builds print*][], has the result. The suite tests what a compiler must
take, one feature at a time; what programs do with several at once is
run too, a corpus of programs written by others, each with its libraries
against the reference compiler's build on the host's machines:
[*A corpus of real programs is run on the host's machines*][]. Left:

- **The workflows on more systems.** `conformance.yml` and `corpus.yml`,
  started by hand, run on Linux alone. Neither is one that runs for
  every change: both need the reference compiler and take minutes.
- **The cases of formats made by the tool**: a command for what scripts
  outside the repository do now, from lists kept in the tool's project,
  with the second compiler beside the first, and a third. More cases
  with it: more values of each type, and every format read as well as
  written.
- **An exact referee**, for results that may differ from the reference
  compiler's by a bit: `language-90.md`, *Arrays: what is still to
  build*, has what it is for.
- **The libraries' own test programs** run as the suite and the corpus
  are, by what is kept. BLAS and LINPACK were run against the
  reference compiler's builds, by a program that is not kept, and
  agreed; so did LAPACK's own
  test programs, in all 94 runs its build makes of them, by scripts that
  are not kept either. The others translate and are not run.

[*A corpus of real programs is run on the host's machines*]: ../design/tooling.md#a-corpus-of-real-programs-is-run-on-the-hosts-machines
[*A project translates its FORTRAN as it builds*]: ../design/tooling.md#a-project-translates-its-fortran-as-it-builds
[*The command is `fortrania`, and its first word what to do*]: ../design/tooling.md#the-command-is-fortrania-and-its-first-word-what-to-do
[*The validation suite of the language prints what the reference compiler's builds print*]: ../design/tooling.md#the-validation-suite-of-the-language-prints-what-the-reference-compilers-builds-print
