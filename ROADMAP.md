# Roadmap

Where Fortrania is going. The stages are in the order they are to be
reached, each named for what it ends with. Each stage
says what it is for, what it needs first and roughly what it takes, and
names where the detail is. It is the least exact of the root documents on
purpose: a stage far off is a paragraph, and is worked out when it comes
near.

| For | Read |
|---|---|
| what a stage's parts are and how each is to be built | the files of `docs/planned`, which [`PLANNED.md`](PLANNED.md) lists; a stage links to the sections it names |
| what is owed or undecided now | [`TODO.md`](TODO.md) |
| what is built, and why it is shaped as it is | the files of `docs/design`, which [`DESIGN.md`](DESIGN.md) lists |

A stage is done when its parts are built and their reasoning is in
`docs/design`; it is then cut down here to a line under *Done*. A stage
that changes is changed here first, and `docs/planned` follows.

## Done

- **The reference sources translate, and agree with the reference
  compiler's build.** NASA's SPICE Toolkit, its main library, its support
  library and its test program: every test family but one whose failing
  cases compare run times, and the values compared to the last bit. The
  check is the translated library's and lives in its repository.
- **A round for speed.** On the reference sources' test program the
  translation takes less processor time than the reference compiler's
  build at `-O2`. `docs/design/emitted-code.md` has each change with its
  measurement.
- **The command and the build package**, `fortrania translate csharp` and
  translating as a step of a build, with development packages from every
  merge.
- **`COMPLEX`**, of single and of double precision: its constants, its
  arithmetic, its functions, and its place in `DATA`, `EQUIVALENCE`
  and input and output. On Windows every result measured is the
  reference compiler's to the bit.
- **Input and output as a whole.** What a file name stands for is one
  policy of a `FortranIO`'s over providers that only give bytes, shared
  by as many contexts as a host gives it to; what several threads may do
  with it, and how the runtime's objects come by one another, are
  written down and held by tests. `docs/design` has each, in
  `input-output.md`, `files.md`, `files-in-memory.md` and `runtime.md`.

## All of FORTRAN 77

Fortrania began as a translator of the FORTRAN 77 that its reference
sources use. This stage makes it a translator for the language, which is
what the libraries written in it need: most of the numerical libraries
of that time lean on jumps and common blocks, which the reference
sources happen never to use. Much of it is built, and each line below
says of itself whether it is.

- **Jumps are built**: `GO TO` in its three forms, the arithmetic `IF`,
  `ASSIGN`, `ERR=` and `END=`, alternate returns, statement labels and a
  `DO` that ends at a label, which is more than the jumps of the
  libraries counted. Two kinds are refused and not built, since no
  source counted has either: a jump into a block, and a jump from one
  entry point's statements into another's. [*A jump is
  written as a jump, and a label as a label*][], and [*Jumps:
  what is left*][].
- **Common blocks across projects.** `COMMON` and `BLOCK DATA` are built
  for the libraries of one project: [*A common block is
  storage of the context, declared by each library and taken on its
  first use*][]. [*Common blocks: what is left*][], has the rest.
- **`COMPLEX`, measured on Linux and FreeBSD.** On Windows it is the
  reference compiler's to the bit, near the largest and the smallest
  numbers too. [*`COMPLEX`: what is left*][].
- **Input and output is built**, statements and formats, and what a
  format writes and reads is set against the reference compiler by
  cases that are made: [*Formats are set against the
  reference compiler by cases that are made*][].
- **Hollerith constants outside a format are translated**, in `DATA`,
  in an assignment and as an argument, and with them every library of
  FORTRAN 77 that was counted is translated whole.
- **Tab-form source**, and the smaller refusals the translator lists.
- **A setting that has a unit reached again throw**, as the reference
  compiler has one. A unit that calls itself is refused already.
- **Storage of two gigabytes or more in a program unit.**
- **The functions compilers add to the language's own**, surveyed and
  ported in one round, and with them the sizes of integer and logical
  the platform has a type for. After what the libraries need.
- **The language is covered by tests of its own**, and not by one
  library's: the validation suite of the language's own time, 192
  programs, is kept with a tool that runs it, and prints what the
  reference compiler's builds print. [*The validation suite
  of the language prints what the reference compiler's builds print*][].

**Where the libraries stand**, each counted through both stages of a
translation: all eight translate whole, the largest with what it has of
the next language, and its own test programs give what the reference
compiler's build gives. [*What the libraries still need, counted*][] has
the table and what is still wanted.

It needs: nothing of the stages here, and the first release waits for
it. [*FORTRAN 77 that Fortrania does not handle yet*][],
[*Jumps: what is left*][], [*Storage of two gigabytes or more in a program
unit*][], [*Conformance against a reference compiler: what is left*][] and [*A
tree between the analysis and the writers*][].

## A first release

What stands between a translator of all of FORTRAN 77 and packages on
nuget.org with no label after their version: the first release is of
the whole language and not of what one library uses. A release with a
label may come before it, where a translated library needs a released
package to refer to. The
cleanup round against the C# rules is done, and with it the file of what
a run reported and one way of naming the settings under `emit`. Left, in
this order, since each changes what the next looks at:

1. **What the packages show a caller is reviewed whole**, so that what
   is public at the first release is meant to be. `TODO.md` has it.
2. **A translated library says what made it:** the build package tags
   the package of a project it translates, and a scaffold writes that
   package's page. [*A library translated with Fortrania
   says so*][].
3. **The release pipeline**, which publishes the packages and attaches
   the command, as a program that stands alone, to the release on the
   repository's host; where it runs; and the check that a released
   version is not built again. `TODO.md` has each, and [*What the
   command does not do yet*][] the program.

It needs: *All of FORTRAN 77*, and the translated library's repository
to have committed a translation made with the packages, which is the
proof that they serve.
[*Before Fortrania is published*][], has what is settled of the
pipelines.

## FORTRAN before 77

FORTRAN 66 and the dialects around it are for the most part what *All of
FORTRAN 77* already covers. What differs is a short list, each a setting of a
translation:

- **A `DO` loop runs at least once**, where FORTRAN 77's may run not at
  all.
- **Text is kept in numbers**, by Hollerith constants in `DATA` and in
  calls, since the language has no `CHARACTER` type. Built already:
  [*A Hollerith constant is a character constant that a
  number may take*][].
- **The extensions of the compilers of the time** that a program at hand
  turns out to need, each added when one does.

It needs: *All of FORTRAN 77*. It is small beside it.

## Fortran 90 and 95

A few small forms of it were taken first, where they are simple and
change nothing for FORTRAN 77: [*Small forms of later Fortran are taken
where they are simple and change nothing*][].

The largest stage, several times what FORTRAN 77 has taken. It is under
way, ahead of the end of *All of FORTRAN 77*, because the largest
library counted wanted it: what that library uses is built, and
[`FEATURES.md`](FEATURES.md) counts what is built of each standard,
feature by feature.

Built: free-form source, with a reader of its own; kinds; statements
over whole arrays and sections, with the functions that take the largest
and the smallest of one; `SELECT CASE`; modules of constants and of
procedures, `USE`, and one name for several procedures; procedures
inside procedures that use nothing of their host; the allocatable array
of a routine, on a descriptor; and the conditions of the C
preprocessor. Each of these took what a library at hand wanted and
refuses the rest by name, and the design of each says what.

Three things the translator rests on stop holding, and are met in part:

- **Every argument is an address.** An array of assumed shape brings its
  bounds with it, so a call passes a description of the array and not
  only where it starts. The descriptor is built; the call that passes
  one is not.
- **No procedure calls itself.** Kept state, the layout of working
  buffers, and a large local array kept in its unit's block all rest on
  that. A `RECURSIVE` subroutine is taken, with its large arrays from an
  arena at every call; a `RECURSIVE` function is not yet.
- **Every size is known when translating.** An allocatable array of a
  routine is sized as the program runs; one that is kept, of a module or
  an argument, and a pointer are not yet.

Left of the language, largest first: derived types; arguments of assumed
shape and the interfaces that tell a caller of them; the variables of a
module; optional and keyword arguments; defined operators; and some
seventy more procedures of the language. Fortran 95 adds little to that:
`FORALL`, and procedures declared `PURE` or `ELEMENTAL`. What was taken
in part is finished in one round first, as `TODO.md` has it.
`docs/planned/language-90.md` has the designs:
[*Arrays: what is still to build*][], [*Modules: what is still to
build*][], [*Free form: what is left*][] and [*The C preprocessor: what
is left*][].

It needs: *All of FORTRAN 77*, and the tree one step higher than it is, with an
element of an array and an argument passed by reference still seen as
that. [*The language written and the safety of what is
written are two choices*][], has that step, which the checked ways of
reaching memory need as well.

Speed is taken up beside it, from what the functions over arrays have
made worth it: first the kernel, whose product of matrices is built, in
strict arithmetic with the textbook's bits and in fused arithmetic at
four levels of nearness; then the rest of
[`docs/planned/optimization.md`](docs/planned/optimization.md), the
other work over many elements and what can be seen of whole routines
among them, by priority.

## Fortran 2003 and after

Not planned in any detail.

- **Fortran 2003:** types that extend one another and procedures bound
  to them, which the target language has close counterparts for; working
  with C; procedure pointers; stream input and output.
- **Fortran 2008 and 2018:** submodules, `BLOCK`, `DO CONCURRENT`, and
  more of working with C. Coarrays make one program of several images
  running side by side. An image is close to what a context is already,
  a copy of a program's state, so they are seen as a group of contexts,
  of a number fixed when it is made, that reach one another's memory,
  each on a thread of its own. *Fortran 90 and 95* is designed with that
  group in mind, and it is built when something needs it. How one image
  reaches another is to be one contract with transports behind it, as
  PRIF, the Parallel Runtime Interface for Fortran that LLVM's flang
  takes up, is one interface to a runtime of coarrays: threads of one
  process first, by plain copies; then processes of one machine, by
  memory they share; graphics processors, by their own one-sided
  writes, as NVSHMEM has them; and a network, by remote direct memory
  access through libfabric, UCX or MPI's one-sided calls. One image
  writing into another's memory and waiting only at a `SYNC` is what
  those transports do best. The memory each needs is in
  [`docs/planned/memory.md`, *A context's native memory comes from one
  heap*](docs/planned/memory.md#a-contexts-native-memory-comes-from-one-heap);
  a sum over images keeps the order each arithmetic fixes, in
  [`docs/planned/optimization.md`, *Sums and their
  order*](docs/planned/optimization.md#sums-and-their-order).

It needs: *Fortran 90 and 95*.

## Beside the stages

These follow no stage. Each can be taken when it is wanted, and says what
it needs.

**What a translation is written as.**

- **Another .NET language**, Visual Basic or F#, through the runtime's
  package, and **ways of reaching memory that are checked**, chosen by a
  setting and not by the language. They need the tree finished, and the
  checked ways need it one step higher. [*The language
  written and the safety of what is written are two choices*][].
- **Back ends beyond source text:** compiling in memory, writing
  intermediate language, and expression trees, each of which makes
  FORTRAN loadable as a program runs. [*Back ends beyond C#
  source*][].
- **A language outside .NET.** Possible, since the tree is not C#'s; the
  runtime written again in that language is the larger part. Not
  planned.
- **Passes of a user's own**, once the tree is public.
- **A managed layer over a translated library, made from a description**
  of its routines and not written by hand. An idea, to be looked at when
  the first such layer is wanted. [*A managed layer made
  from a description*][].

**What the runtime offers.**

- **Pinned and pooled memory for a context's heap**, and
  **a context's environment variables.** [*A context's
  native memory comes from one heap*][] and [*A context's environment
  variables*][].
- **More of what a host gives input and output**: a hosting package's
  calls, a provider that refuses every file, native memory mounted as a
  file, and names on a network. [*What a `FortranIO` and its providers
  do not do yet*][].
- **A pool of contexts** for a host that serves many callers.
  [*One caller at a time, and a pool of contexts*][].
- **The runtime handed out as source.** [*The runtime can
  be handed out as source*][].
- **Numbers written and read as text without a string for each**, for
  speed. [*Numbers as text, without a string for each*][].
- **Numbers that are not FORTRAN's alone, and the kernel, in a library
  of their own.** The complex types, the error function when it is
  written, a floating point number of 128 bits if one is, and the
  kernel with its planner: each is of use to a program that has nothing
  to do with FORTRAN. Their place is a base library,
  `Dracocephalum.Numerics`, in a repository of its own, which knows
  nothing of FORTRAN. The kernel has moved there, after the first
  rounds of its tuning and sooner than once it had settled: its tests
  were most of the runtime's and ran with every change to the
  translator, and a library by itself is raced against other libraries
  with no translation between. The rest are the runtime's until they
  follow. Decided for it:
  - **The runtime always stands on it**: there is no runtime without
    the library, and no kernel kept back in the runtime for when it is
    missing.
  - **What the kernel works by is given to it as a plan**, the one its
    [`docs/planned/planner.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/planner.md)
    has, read from a file or made in code, checked as it is made and
    never changed
    after; neither assembly sees into the other. The settings a host
    makes, the `FORTRANIA_` variables and the application's, stay the
    runtime's to read, which makes the plan from them and hands it
    over. Variables of the library's own may come later, for speed
    alone, and only where the runtime hands nothing over.
  - **Arrays of many dimensions are the library's own, and lie column
    after column.** The platform's package of tensors is not taken as
    a dependency: it is no part of the platform's base, so a runtime
    handed out as source could not carry it, and its sums go by the
    width of the processor's vectors, where a plan promises bits. Its
    arrays lie row after row, count a step in elements and never
    backwards, and have no lower bounds, where an array of Fortran
    needs each of those otherwise. So the library has types of its
    own, laid out and named as the platform's are wherever that
    serves, and column after column alone: nothing reads an array the
    other way, and whoever mixes the two does so knowingly. What is
    needed is brought over a path at a time from the platform's source,
    under its licence and named in each file, and each routine only
    once what it does to the bits is known; a whole library of such
    arrays is for later.
  - **One package, its parts in namespaces**: the kernel and planner,
    the arrays, the complex types, numbers of more precision.
  - **Tests in two sizes.** Most of the kernel's cases come of crossing
    every shape with every order and every path; a quick set, taken
    with every change, crosses the shapes and paths with the orders the
    levels take, and the whole is run by hand and at checkpoints. What
    the quick set must keep is found by the faults the tests were
    proved with.
  - **The runtime can still be handed out as source**: the library's
    source goes in its package as an archive, with a hash of it in the
    assembly. Taking the source from there is the rare case, and is
    built when that mode is.

**What a translation reports.**

- **A code for each kind of message**, once the set has been designed as
  a whole. It waits for nothing and nothing waits for it.
  [*What a translation reports is written to a file, and later has
  codes*][].

**Variants of a translation.**

- **Extended precision**, **characters of 16 bits**, and **messages in
  other languages.** `docs/planned/product.md` has a section for each.
- **A setting for each variance from the reference compiler.**

**The platform.** .NET 10 first, and .NET 11 beside it when it is
released; `docs/planned/product.md` has it under that name.

[*A Hollerith constant is a character constant that a number may take*]: docs/design/source.md#a-hollerith-constant-is-a-character-constant-that-a-number-may-take
[*A common block is storage of the context, declared by each library and taken on its first use*]: docs/design/memory.md#a-common-block-is-storage-of-the-context-declared-by-each-library-and-taken-on-its-first-use
[*A jump is written as a jump, and a label as a label*]: docs/design/language-77.md#a-jump-is-written-as-a-jump-and-a-label-as-a-label
[*Formats are set against the reference compiler by cases that are made*]: docs/design/input-output.md#formats-are-set-against-the-reference-compiler-by-cases-that-are-made
[*Small forms of later Fortran are taken where they are simple and change nothing*]: docs/design/language-90.md#small-forms-of-later-fortran-are-taken-where-they-are-simple-and-change-nothing
[*The validation suite of the language prints what the reference compiler's builds print*]: docs/design/tooling.md#the-validation-suite-of-the-language-prints-what-the-reference-compilers-builds-print
[*A context's environment variables*]: docs/planned/runtime.md#a-contexts-environment-variables
[*A context's native memory comes from one heap*]: docs/planned/memory.md#a-contexts-native-memory-comes-from-one-heap
[*A library translated with Fortrania says so*]: docs/planned/product.md#a-library-translated-with-fortrania-says-so
[*A managed layer made from a description*]: docs/planned/product.md#a-managed-layer-made-from-a-description
[*A tree between the analysis and the writers*]: docs/planned/emitted-code.md#a-tree-between-the-analysis-and-the-writers
[*Back ends beyond C# source*]: docs/planned/product.md#back-ends-beyond-c-source
[*Before Fortrania is published*]: docs/planned/product.md#before-fortrania-is-published
[*Common blocks: what is left*]: docs/planned/memory.md#common-blocks-what-is-left
[*Conformance against a reference compiler: what is left*]: docs/planned/tooling.md#conformance-against-a-reference-compiler-what-is-left
[*FORTRAN 77 that Fortrania does not handle yet*]: docs/planned/language-77.md#fortran-77-that-fortrania-does-not-handle-yet
[*Jumps: what is left*]: docs/planned/language-77.md#jumps-what-is-left
[*Numbers as text, without a string for each*]: docs/planned/input-output.md#numbers-as-text-without-a-string-for-each
[*One caller at a time, and a pool of contexts*]: docs/planned/runtime.md#one-caller-at-a-time-and-a-pool-of-contexts
[*Storage of two gigabytes or more in a program unit*]: docs/planned/memory.md#storage-of-two-gigabytes-or-more-in-a-program-unit
[*The language written and the safety of what is written are two choices*]: docs/planned/product.md#the-language-written-and-the-safety-of-what-is-written-are-two-choices
[*The runtime can be handed out as source*]: docs/planned/product.md#the-runtime-can-be-handed-out-as-source
[*What a `FortranIO` and its providers do not do yet*]: docs/planned/files.md#what-a-fortranio-and-its-providers-do-not-do-yet
[*What a translation reports is written to a file, and later has codes*]: docs/planned/translation.md#what-a-translation-reports-is-written-to-a-file-and-later-has-codes
[*What the command does not do yet*]: docs/planned/tooling.md#what-the-command-does-not-do-yet
[*What the libraries still need, counted*]: docs/planned/language-90.md#what-the-libraries-still-need-counted
[*`COMPLEX`: what is left*]: docs/planned/language-77.md#complex-what-is-left
[*Arrays: what is still to build*]: docs/planned/language-90.md#arrays-what-is-still-to-build
[*Modules: what is still to build*]: docs/planned/language-90.md#modules-what-is-still-to-build
[*Free form: what is left*]: docs/planned/language-90.md#free-form-what-is-left
[*The C preprocessor: what is left*]: docs/planned/language-90.md#the-c-preprocessor-what-is-left
