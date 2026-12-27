# Beyond the translator as it stands

What comes with publishing and after: variants of a library, messages in
other languages, other back ends, the runtime as source, a managed layer,
and the versions of .NET. One of the parts of what is planned, which
[`PLANNED.md`](../../PLANNED.md) lists; what is built of the same is in
[`docs/design`](../design).

## The routines of extended precision the largest library can call

**Some 130 files of the largest library are left out of what is put
together from it, as its own build leaves them out unless asked.** They
mend a solution step by step, and for that call vector and matrix
routines that compute inside with more digits than they are given and
give back.

- **Those routines are a library of their own, and not written in
  FORTRAN**, so there is nothing of it to translate.
- **To look into**: what it would take to write the few of them that are
  called as routines of our own, with a number kept as a pair of 64-bit
  values, and whether the 130 files then give what the reference
  compiler's give with the original.

## An extended-precision variant

A translator option that maps `DOUBLE PRECISION` to a wider floating-point
type and generates the library a second time, for callers who want less
round-off inside long computations and accept the cost in speed.

What is known before starting: kernel files hold 64-bit values, so results
stay limited by their inputs; .NET has no built-in type wider than 64 bits,
so one has to be written or adopted; the toolkit's convergence tolerances
are tuned for 64 bits and need review; and the regression tests' expected
values no longer apply exactly.

**Two wider types are thought of, for two different wants.** Nothing is
measured yet, and a measurement comes before either is built.

- **A pair of 64-bit values** gives some 31 digits within the range of
  the 64-bit type. Each operation is a short run of ordinary ones, so it
  needs no call and is the same on every processor. It is not a format
  of the standard for floating point, and gives no other compiler's
  digits. This is the one for less round-off.
- **The type of 80 bits** gives some 19 digits and a wider range, and
  is what the reference compiler has as a kind of real on one family of
  processors. It is the one for a program that declares that kind and
  is to give that compiler's digits.
  - **Written out in our own code everywhere**, which is the easiest of
    the wider formats to write, its fraction being 64 bits exactly.
  - **On the processors that have it, the processor's own instructions
    as a faster way** that a caller turns on: .NET cannot write them,
    so they come as machine code beside the runtime, and whole loops go
    into one call, the call being what costs. The four operations and
    the square root are rounded exactly in both ways, so each checks
    the other bit for bit; the other functions stay in our own code,
    the processor's not being exact.

## A variant with 16-bit characters

A translator option that makes the default `CHARACTER` kind a 16-bit unit
and generates the library a second time, so that a caller holding UTF-16
text, a .NET string, a COM string, or `wchar_t` on Windows, passes it
without converting. The two libraries can share one runtime and one
assembly. It is recorded and not planned: converting a short name to bytes
on the stack costs nanoseconds, and the price is a second library to test
and ship. What is known before starting:

- One library has one width throughout. Character values pass between
  units as bare addresses, so units cannot be mixed. The boundary is the
  runtime's input and output: text files are decoded and encoded, and an
  unformatted read or write turns each byte into one unit of the same value
  and back, since the fields of a binary file are of fixed width and some
  code reads characters as raw bytes.
- A kernel still holds bytes, so the variant stores no text a kernel could
  not hold before. File names outside ASCII need no variant: as UTF-8 they
  pass through the byte library untouched.
- Code that takes a character's code to lie below 256 has to be found and
  checked, and so has any `EQUIVALENCE` of character data with numbers.
- It is the default kind's width, and not every character's. Later
  standards have kinds a program declares, the reference compiler's
  32-bit one among them, and each of those would keep a width of its own.
- .NET's `char` is 16 bits on every platform, and `wchar_t` is 32 bits
  outside Windows, so this serves no `wchar_t` caller there.

## Before Fortrania is published

Fortrania was begun beside the library it was written to translate, NASA's
SPICE Toolkit, and moved to this repository with its history. It holds
nothing of the toolkit's, so nothing stops it being published but its
readiness.

**Not before it has been tested on the toolkit, and made fast and clean.**
`ROADMAP.md`, *A first release*, has the order of what is left, and under
*Done* what is behind it: the toolkit's tests agreeing with the reference
compiler's build, the round for speed, and the command with its build
package. One thing of that order is decided here:

- **What is `public` is decided type by type before the first release**,
  the translation settings above all: a published type is a promise. The
  cleanup round against the rules is done.

**Development packages come before all of that.** The translated library
is built in a repository of its own and takes the translator and the
runtime as packages, so packages of a development version are made from
the first pipeline on, long before a release. How they are numbered and
where they go is in [*A package's version is in the code, and
the build says what kind it is*][].

**It is the first repository with pipelines.** Those that build every pull
request and publish each merge are built; the design has them under *A
package's version is in the code, and the build says what kind it is*.
Left:

- **A publishing pipeline, started by a tag and by nothing else.** The
  tag is `v` and the version for everything that follows the root
  `Version.props`, with the component's folder name before it
  (`build/v0.3.1`) for a component with a file of its own. It builds
  the commit the tag names as a release, and publishes to nuget.org
  with trusted publishing, which trades a short-lived token for the
  pipeline's own identity, so that no API key is stored anywhere;
  nothing else ever publishes there. It refuses a tag that is not the
  version in the code, a commit that is not on the default branch, and
  a version nuget.org already has. It also makes the release on the
  repository's host and attaches the command to it as a program that
  stands alone, `tooling.md`, *What the command does not do yet*.
  nuget.org offers trusted publishing to GitHub Actions; a publishing
  pipeline elsewhere, Azure DevOps say, would need a key, and that
  weighs in the choice `TODO.md` lists.
- **Its tests need nothing of NAIF's.** Fortrania's samples are its own,
  checked against the reference compiler by hand, so the pipelines that
  build every pull request and every merge need neither the toolkit's
  sources nor the compiler.
- **The reference compiler comes from the machine, not from a package.**
  No package of the .NET ecosystem carries gfortran, and one would weigh
  some hundreds of megabytes for each platform. The two workflows that
  need it, `conformance.yml` and `corpus.yml`, take the one their
  runner has. Where a runner has none, the pipeline is to install it as a
  step of its own, as the Fortran community's setup action does on Linux,
  macOS and Windows runners. A test that needs it is to look for it on
  the path and, where it is missing, say that it was skipped and why, and
  never pass in silence. None of the tests needs it yet: the conformance
  tool takes it, by `--compiler`.

What is learnt setting these up, the steps, what failed and the rules
that came of it, is written down as it happens, to become rules and
templates of the agentics toolkit for every repository after this one.

## Messages in other languages

Not designed yet; what follows is the idea and what it has to answer. A
program's messages are character constants in its source. A translation
could give each one a number, write them all to a file beside the code,
and have the program ask the runtime for the text of that number in the
context's language, with the constant itself as the answer where there is
none. Languages are then made after the translation and apart from it,
as assemblies or files of their own.

**What makes it possible.** A character value is an address and a length
already, so a message of another length is passed as easily as the
constant; and constants are joined when translating, so a message
written across continuation lines is one text to translate.

**What it has to answer.**

- **Which constants are messages.** Most are not: a keyword compared
  with, a name looked up, a format, a file name. To translate one of
  those is to break the program. So the settings are to say where
  messages are, the argument of a procedure that takes one, the first of
  the reference sources' `SETMSG` say, and nothing is taken for a
  message that the settings do not name.
- **A number that lasts.** One that counts constants in order changes
  when a source does, and every translation made so far with it. A
  number worked out from the text, and from where it is used if the same
  text is to be told apart, stays with its message.
- **No cost where it is not used.** A translation without the setting
  writes the constant as now. With it, a context that has no language
  gives the constant back after one test; one that has a language looks
  the number up in a table, which is to be an index and not a search.
- **Bytes, not characters.** The runtime's text is UTF-8 bytes, and a
  FORTRAN program cuts, pads and wraps by the byte. A message in another
  script can be cut inside a character or wrapped at the wrong width,
  and a longer one is cut where it is stored in a variable of fixed
  length.
- **The language is the context's**, as its files and its console are,
  and not the thread's.

**Who decides what is a message, and when.** The decision is made while
the translator still has the FORTRAN expression and its names, and the
program tree carries the outcome: a node of its own for a message, with
its number and the constant, which a writer turns into the call that
asks. By the time an expression is tree, a constant is an address and a
length and nothing says what it was for.

- **A classifier first.** One question, put for each character constant
  with a small account of its use: its text, its program unit, and what
  it is there as, the argument of which procedure in which position, the
  value given to which variable, a format, one side of a comparison. The
  answer is whether it is a message. The one that comes with the
  translator goes by rules in the settings; another can be given in its
  place, and may know what no rule says.
- **Passes of a user's own later**, when the tree is public, as *A tree
  between the analysis and the writers* has it. A classifier shows a
  caller one small record; a pass shows the whole tree, and every node
  shown is a promise.
- **A message that goes by way of a variable** is not seen where it is
  passed: `MSG = '...'` and, lines later, `CALL SETMSG ( MSG )`. To be
  counted in the reference sources before anything is built for it. A
  rule for a constant assigned to a variable that the same unit then
  passes as a message may be enough, without following values about.
- **Every constant is listed**, in the file the numbers go to, with its
  use and whether it was taken for a message, so that what the rules
  missed can be found by reading.

**How a message is reached.** A constant that is not a message is at a
place in its library's text block, fixed when the program is translated.
A message cannot be: its bytes and its length differ by language. So a
message is reached by its number in a table of addresses and lengths
that the context fills for its language, the constants' own where it
has none. That is one load more than a constant costs, and only
messages pay it.

**A first trial is to take little.** Only what is passed whole to a
procedure that shows it or stores it as one message, an error message
above all, and nothing a program takes apart. Where a procedure wraps
what it shows, it wraps by the byte and at a width in bytes; for a
language whose characters are several bytes, or whose words are not
parted by blanks, the runtime would have to offer the wrapping, by
characters and at the boundaries of words, and the program be made to
use it. That is a change to a program's own routines and not to its
constants, and is not part of a first trial.

## Back ends beyond C# source

The emitter writes C# source text from a tree of its own, with no tree of
C# objects in between: the output's shape is fully ours, the
original comments have to pass through, and there are over a million lines
to write. That is the back end the translated library is built with, and the
only one that runs everywhere, since it needs nothing at run time. The tree
between, under *A tree between the analysis and the writers*, is the
translator's own and keeps all three; each back end below starts from it.

Analysis is to leave nothing in its result that only a C# emitter could use,
so that other back ends remain additions. Three are wanted, none before the
C# one works. All of them make FORTRAN loadable at run time, as a plug-in to
a .NET program, which the C# back end alone does not.

- **Compile the emitted C# in memory.** The same emitter, then the C#
  compiler as a library. It costs nearly nothing to build, and a large
  dependency and a compile at start-up to use. It needs a just-in-time
  compiler.
- **Emit intermediate language directly.** A second emitter and real work,
  wanted mainly for `GO TO`: a branch there can go anywhere, where C# cannot
  jump into a block. It also needs a just-in-time compiler.
  - *It is to be a target of the command as well,* named where `csharp`
    is today, `fortrania translate il`. What it writes is intermediate
    language as text, a file for each program unit as the C# target
    writes one, and a project of the SDK for such files,
    `Microsoft.NET.Sdk.IL`, which has the platform's assembler build
    them. So a translation is still source that a build compiles, a
    comment of the FORTRAN can still pass through, and translating as a
    step of a build works as it does. It needs no C# compiler and nothing
    at run time.
  - *What that project needs is to be found out first:* the SDK is a
    package that a project names with its version, it fetches an
    assembler for the system it builds on, and how far its makers
    support its use outside their own repositories is not known here.
  - *The word is `il`*, which is what the platform's own tools and
    documents say. `msil`, its older name, and `cil`, the standard's,
    stand for it where typed whole: *What the command does not do yet*.
- **Build expression trees.** `System.Linq.Expressions` has an interpreter,
  so this is the one that can run FORTRAN where no code can be generated,
  slowly. Its jumps can enter a block too.

What expression trees accept was measured on .NET 10 and shapes that back
end. A by-reference parameter works, as does passing an array element by
reference, compiled and interpreted. A pointer type is refused outright. A
`Span<T>` is refused as a local and through its indexer, and as a parameter
compiles to an invalid program. An address held as a native integer is an
ordinary value there: it can be a parameter, be moved by an offset and be
passed on, and the memory behind it is read and written by calling small
unsafe helper methods of the runtime, one to read and one to write. A helper
that returns a reference is no use, since a call cannot be assigned to.

So that back end has two possible shapes, to be chosen when it is built:

- Addresses as native integers, over the same unmoving memory as the C# back
  end. It shares the runtime and can call compiled translated code and be
  called by it, at the cost of a helper call for every element.
- Managed arrays with an offset, never a pointer or a span. Its code is
  verifiably safe where the C# back end's is not, and it shares nothing.

Neither shape is tied to expression trees; *The language written and the
safety of what is written are two choices*, below, has what each means for
a translation written out as source. The second, written out, is how a
language without pointers or spans, Visual Basic for one, could be a
target of the translator with every access checked: an array argument is
an array and a
starting index, a single value is passed by reference, and text is bytes
with an offset and a length. Three things about it are worth knowing ahead:

- FORTRAN 77 has no recursion, so a local array can be allocated once and
  kept by the library instance; after the first call nothing is allocated.
- Every array access is bounds-checked, and an array argument costs two
  values where a pointer costs one.
- A call that leans on arguments being passed by address has no direct
  form. A single value given where an array is expected needs a temporary
  array copied in and out, and storage read as another type, by such a call
  or by `EQUIVALENCE`, needs runtime helpers that copy or reinterpret bytes.

None of these is for the translated SPICE library, which ships as compiled
C# so that it runs where code cannot be generated at run time.

## The language written and the safety of what is written are two choices

Nothing here is built, and none of it comes before the first release. It
is written down so that the tree and the runtime are not shaped against
it. Two things a translation could be asked for are kept apart: which
language its source is in, and how much of what it does to memory is
checked. Neither decides the other.

**How memory is reached, from least checked to most.**

- **Addresses, unchecked.** What is built. Every value is behind an
  address, nothing checks a subscript, and the speed is what that buys.
  Its memory need not be native for this: with a context's blocks taken
  from the pinned object heap, under *A context's native memory comes
  from one heap*, all of it is the collector's, and still reached by
  address.
- **Checked, with spans and references.** A convention of its own: a
  single value is passed by reference, an array or a character value as a
  span, kept state lies in arrays, and a procedure argument is a
  delegate. A subscript outside its array is then an exception and no
  longer a store somewhere else. It is slower by the checks, and by how
  much is to be measured before it is built. Storage read as another
  type goes through the framework's reinterpreting of a span.
- **Checked, with arrays and offsets.** The second shape under *Back ends
  beyond C# source*, for a language that has neither pointers nor spans.

A translation's settings would name the convention, as the command names
the framework a scaffold targets today, by `--framework`. The first is the
default and stays the one the measurements are made on. The word is taken
already in the code, by `EmitConvention`, for how procedures are named and
how results and the lengths of text are passed; this choice is to have a
name of its own.

**Which language is written.** A writer decides spelling and nothing
else, so a language is a writer over a tree that holds only what the
language has. Two routes follow, and they differ by convention and not
by language.

- **Another .NET language over the unchecked convention, through the
  runtime's package.** The nearer route, and the one to try first. An
  address is a native integer in the language, and the runtime, which
  such a translation refers to as a package and cannot take as source,
  has small procedures written in line that read and store through one.
  The tree and its passes stay as they are; the writer spells a
  dereference as a call. What each language lacks is made up for in the
  tree before its writer runs:

  | In the tree today | Visual Basic | F# |
  |---|---|---|
  | a read or a store through an address | the runtime's procedure | its own native pointers, or the same |
  | buffers taken from the stack | not there: the arena only, which a context can already ask for | its own |
  | the address of a local | not there: such a local lies in the buffers | its own |
  | a call through the address of a procedure | the runtime's procedure for that many arguments | the same |
  | a character constant as bytes in the assembly | the library's block, loaded by the runtime | the same |

  Nearly every argument is an address or a whole number, so a procedure
  of the runtime for each count of arguments covers the calls through
  addresses. Integer arithmetic that wraps, division of whole numbers,
  and a real value cut to a whole number are spelled differently in each
  language, and are the writer's.
- **Any language over the checked convention with arrays and offsets.**
  A tree that is legal for the language with the least can be written by
  every writer, the C# one among them. It is the slowest of the three and
  shares nothing with compiled translations of the other conventions.

**Languages outside .NET.** The tree is not C#'s: Rust, Go and C each
have addresses, and a writer for one is the smaller part of the work. The
larger part is the runtime again in that language: formatted input and
output, the character procedures, a context and its memory. C would add
what its compilers differ in, which is settled there by conditional
compilation and is a reason against it. None is planned.

**What has to hold for any of this,** and is checked when the tree is
finished, under *A tree between the analysis and the writers*:

- Every statement is a node; none is text a writer passes through.
- A pass that works on meaning (a scalar argument in a local, a loop
  done at once, equality tested as equality) runs before a convention is
  chosen and serves all of them. A pass that works on where memory lies
  (the local buffers, a library's block of constants) belongs to the
  convention it is for.
- The checked conventions need the tree one step higher than it is: an
  element of an array, a part of a character value and an argument
  passed by reference are still to be seen as that, where today they
  are already an address and arithmetic on it. Lowering from that to
  addresses is then one pass, and to spans another.

## The runtime can be handed out as source

Translated code needs the Fortrania runtime. [*A project file
is written only when asked*][], has the ways that are built: its package in
the translator's own version, which is the default for a library and a
program alike, or a project. One more is decided and not built: the
runtime's own source files written out beside the translated ones, so
that everything compiles into one assembly with no second file to ship.
It suits a program, a plugin, a trimmed or ahead-of-time compiled
program, and anyone who has to vet each dependency. Its cost is that a
fix to the runtime reaches such a user only when the files are written
out again, so it is asked for and never the default.

The runtime is its own project and assembly, never part of the
translator, and translated code references nothing else of Fortrania. Its
source files are to be embedded in the translator as resources, the very
files the runtime assembly is compiled from, so that there is no second
copy to drift, and a setting is to choose them. A package that delivers
the same files as source, for use without the tool, can follow.

For the files to compile in a project that is not ours, the runtime keeps
to these rules, all of which hold today:

- It depends on nothing but the base class library and the numerics
  library, `Dracocephalum.Numerics`, whose source is to go with it as
  [`ROADMAP.md`](../../ROADMAP.md) has it.
- Each file stands alone: it states its own `using` directives and nullable
  setting, and relies on nothing the repository's build configuration
  supplies.
- Its types are public in the runtime assembly and internal when compiled
  into another, decided by one conditional compilation symbol, so that they
  do not become part of that assembly's own surface.
- Its namespace is fixed, and the emitter writes the same code for either
  way.
- Each file carries the licence header, since the file then travels alone.

The project that receives the files has to allow unsafe code, as the
translated code needs in any case.

## A library translated with Fortrania says so

A library translated with Fortrania is published under a name of its own,
by what it is and not by what made it. Its package has its own terms, its
own version and its own support, and a name beneath Fortrania's would say
of each what is not so: [*A translation keeps the terms of
its sources*][]. What makes such libraries one family is what each package
says of itself. Not built, and to be before the first release, so that
the first library another packs has it.

- **The build package tags the package.** A project that translates as it
  builds, and is packed, gets `fortrania` among its package's tags, so
  that a search for the tag lists the family. A property of the project
  turns it off.
- **A scaffold writes the package's page.** Where `--scaffold` writes a
  project file it writes a page for the package beside it, where there is
  none, and the project file packs it. The page says the library was
  translated with Fortrania and where that is, and has a place for each
  thing its owner is to say: what the library is, what it does not do,
  its terms and where to ask.
- **Fortrania's `README.md` lists them**, a line each, by hand.
- **The library's repository has the topic `fortrania`** on its host,
  beside the topics of what the library is, so that the topic lists the
  family there as the tag does among packages. Its owner sets it, since
  it is a setting of the repository and no file; the scaffold's page says
  to. Such a repository is named for the library, with no prefix of
  Fortrania's, and each library has a repository of its own: its terms,
  its versions and its issues are its own.

Open:

- **Whether the tag is added unless turned off, or only when asked for.**
- **What the page says of the terms.** The translator cannot know them,
  and a page that guessed would be wrong where it matters most. The page
  is to leave them for its owner and say that it has.

## A managed layer made from a description

An idea, not decided. A translated library takes addresses and lengths,
as the FORTRAN did, and whoever publishes one writes a second layer over
it for a .NET caller: one that takes strings, spans and ordinary types,
pins what it is given, sizes the buffers for what comes back, checks the
library's own error state and throws. Most of that follows, routine by
routine, from the arguments and a few facts the source does not state.
The translator could write the layer from a description that states
them.

- **What the translator already knows:** each routine's arguments, their
  types and dimensions, and what the routine reads and writes through
  each, which the analysis works out across the program.
- **What a description would add:** which results have a length to be
  sized and by what, which arguments belong together, the names a caller
  is to see, which routines are left out, and how an error of the library
  is found and what it becomes.
**The shape it has been thought through to**, to be confirmed when it is
built:

- **Extension methods over the library's class**, and over a module's
  class for the procedures of a module, each under the routine's own
  name. C# takes the method of the class where addresses are given and
  the extension where spans and values are, so the two stand side by
  side. Nothing of the library changes, and the layer is an assembly of
  its own.
- **Three layers, each depending only on the one before.** The
  translator and the runtime: addresses, and no type but those
  translated code itself uses, as the descriptor of an array is.
  A package of views over managed memory: a matrix and its like, the
  pinning, and the way from a view to a descriptor; it refers to the
  runtime, and the runtime never to it. And the layer made for each
  library, which refers to the library and to the views. No type of a
  matrix is among the translator's or the runtime's.
- **What is written with no description at all:** a value that is read
  is passed by value, one that is written by `ref` or `out`, an array as
  a span, a logical as a truth value, text as a span of characters or of
  bytes, and what a function gives as its value. C# tells all of those
  apart, so a name that stands for several procedures is a set of
  methods here with no types made to mark an address.
- **Arrays of more dimensions than one are views of the second layer**,
  over a span and its dimensions: stored column by column as the
  language has them, which an array of two dimensions of C# is not, and
  with the rows declared kept apart from the rows in use, which the
  layer then gives for the caller. They are still to be designed,
  beside the descriptor, which is built and holds nearly the same:
  `language-90.md`, *Arrays: what is still to build*.
- **A procedure that is passed in is a delegate of the managed
  signature.** Translated code takes a procedure as the address of a
  static method and an object that is handed back to it. The layer
  gives the delegate as that object, and a method written for the shape
  of the call that turns the addresses into what the delegate takes. An
  array has no length there, so the delegate is given a reference to its
  first element unless the description says where its length is.
- **Beside it, a signature that takes a routine of the library as it
  is**, with no way round through managed code, and a reference to each
  routine written ready for it; and signatures between the two, that
  take the address of a managed method, where a host wants them.
- **Speed is not first here.** The form that serves at the cost of a
  call more is the right one. The methods that take addresses are always
  there for a caller that counts.
- **What makes it needs what the translator knows of each argument**,
  which the summary of a project holds, so it can stand apart from the
  translator.

It is to be looked at when the first such layer is wanted, which is the
translated toolkit's, before that one is written by hand. Open:

- **Whether a description is less work than the layer.** A library whose
  routines follow a few shapes gains; one where each is its own case does
  not, and the hand-written file is then the honest form.
- **Whether what makes it is a command of the translator's, a plugin or
  a tool of its own.** It reads the summary in each case.
- **Under whose terms what is made stands.** It is made from a
  description that is its owner's and from the translator's knowledge of
  the sources' arguments, and not from the sources' text.
- **What it costs a call**, measured in the benchmarks here, against the
  same layer written by hand.

## .NET 10 first, and .NET 11 beside it

The libraries target .NET 10, the release supported for longest, until
November 2028, and what is built for .NET 10 runs on .NET 11 as well.
Where .NET 11 has an API worth using, its new helpers of the vector types
among them, a project targets both, `net10.0;net11.0`, so that its package
holds a build for each, and the code that uses the API is under `#if
NET11_0_OR_GREATER`, the symbol the SDK defines. Whether the processor has
an instruction set is asked when the code runs, `Avx2.IsSupported` or
`Vector256.IsHardwareAccelerated`, never by a symbol. Translated code is the
same for both; only hand-written code carries the condition. Building both
needs the .NET 11 SDK.

.NET 11 does not start on an x64 processor below x86-64-v2, which adds
SSE4.2 and POPCNT among others; Windows 11 asks the same, and so does every
processor Windows 10 supports. That is no reason here to stay on .NET 10,
which is chosen for its support, not for older hardware.

[*A package's version is in the code, and the build says what kind it is*]: ../design/tooling.md#a-packages-version-is-in-the-code-and-the-build-says-what-kind-it-is
[*A project file is written only when asked*]: ../design/translation.md#a-project-file-is-written-only-when-asked
[*A translation keeps the terms of its sources*]: ../design/translation.md#a-translation-keeps-the-terms-of-its-sources
