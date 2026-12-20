# Fortran 90: the designs to build from

What is decided of Fortran 90 and not built yet: the rest of arrays and
modules, the C preprocessor's lines, and what the libraries still need of
it. One of the parts of what is planned, which
[`PLANNED.md`](../../PLANNED.md) lists. What is built of the same is in
[`docs/design/language-90.md`](../design/language-90.md), each feature
under a heading of its own with what it still refuses by name, and the
reader of free form and the preprocessor's conditions are in
[`docs/design/source.md`](../design/source.md).

## What the libraries still need, counted

Eight libraries of the language's time stand for what a translator of
FORTRAN 77 is for, beside the reference sources. Each was translated,
the files refused set aside, and the rest translated again, until
nothing was refused: so that what the second stage of a translation
refuses is counted with what the first does.

| Library | Files | Refused |
|---|---|---|
| BLAS | 147 | 0 |
| LINPACK | 176 | 0 |
| EISPACK | 75 | 0 |
| FFTPACK | 50 | 0 |
| MINPACK | 23 | 0 |
| QUADPACK | 70 | 0 |
| ODEPACK | 3 and 3, of 96 units each | 0 |
| LAPACK | 2,038 | 0 |

The largest, LAPACK, has besides its files in fixed form 26 in free form
and 5 with the C preprocessor's conditions. All of it translates, and what is
written as its own build compiles to 2,097 program units. Its own test
programs write what the reference compiler's write, line for line but
for the time taken, in all 94 runs its build makes of them over 84
inputs. One count differed, in one routine that reads a variable the
library's release never sets; its later sources set it. The reference
was built without optimisation, so nothing is said of speed yet.

What is still wanted:

- **ODEPACK is two libraries in one folder**, of single and of double
  precision, three files each, and the helpers of the one are in the
  other under the same names, twelve of them. Each set is translated
  whole. Given together they are refused, each name said with both
  files. Still open: whether a procedure two files define word for
  word is taken once, with a warning, so that the folder is given as it
  is published. *A routine that a referenced library already has*,
  under the settings, is the same matter between libraries.
- **A setting that says how a file's lines end**, a line feed only or a
  carriage return too, for a file the count reads wrongly. None was
  met; the warning says when one is.
- **The routines of LAPACK that want extended precision** are left out
  of its build: [*The routines of extended precision the largest library
  can call*][].
- **Not counted yet**: SLATEC, a collection in the older styles, and
  the standards of fundamental astronomy of the IAU in FORTRAN 77,
  which come with a test program and the values expected, and whose
  terms say how what is derived from them may be named. Each one's
  terms are to be read before a translation of it is kept or handed
  out.

## Arrays: what is still to build

Statements over arrays, the functions that give one value from the
elements of an array, array constructors, `TRANSFER` and temporary
arrays are built: [*A statement over arrays is written as the loops it
stands for, before anything else looks at the unit*][]. So are the
descriptor and the allocatable array of a routine: [*An allocatable
array of a routine is an address, a record of it, and its bounds as
variables*][]. Each of those headings ends with what it refuses by
name. What follows is the design for the rest, as discussions of
2026-12-11 and 2026-12-12 left it.

### The translator

- **A section passed to a routine of FORTRAN 77** is its address where
  its elements lie together, and is copied in and out through a
  temporary array where they do not.
- **How a loop is written is decided in one place.** It writes the
  plain loop. *Speed*, below, is what that place is for later.

### The descriptor

Built: one descriptor for every number of dimensions, generic in the
type of the element, laid out as the standard of 2018 has it for C,
with a stride in bytes; and a type for each number of dimensions, one
to seven, which is that descriptor with room for its dimensions. Its
first use is the allocatable array of a routine. Still to come:

- **It is made only where an array has to bring its shape**: across a
  call to a procedure that takes an array of assumed shape, and for an
  allocatable array or a pointer. Inside a routine the translator knows
  the shape and writes loops.
- **Eight to fifteen dimensions** come with the standard that has them.
- **It can be given as the descriptor the standard of 2018 has for
  working with C.** Each compiler chooses the sizes of what follows the
  address, the size of an element and the version, so a library another
  compiler made is given a copy in that compiler's layout.
- **A host is given a descriptor and does not write one**: made from a
  span or an array of the platform, its extents are those of the
  memory. A bare address says nothing of how much is behind it, now as
  before.
- **The arrays of FORTRAN 77 stay bare addresses**, as they are, with
  nothing of what is written for them changed. The two meet at a call:
  an old array passed where a descriptor is taken has one made for it
  where the call is, and a descriptor passed where an old array is
  taken gives its address where its data lies together, and is copied
  in and out where it does not.

### The second step: descriptors across calls

With the least of the language that needs them. No library counted has
these in fixed form, so the tests are programs of our own set against
the reference compiler and the second, and the test programs of others
where their terms allow. Left:

- **An argument of assumed shape**, and the `INTERFACE` block that
  tells a caller of it.
- **An allocatable array of a module, or one that is an argument.**
- **Pointers.**

### Shapes that do not agree

- **Known when translating**, both of them: the translator refuses the
  statement. Built.
- **Known only as the program runs**: looked at in a checked build, as
  bounds are. The reference compiler does not look either unless asked.
  Otherwise the loops run over what the left side has.
- **What a host passes** cannot be looked at where it is a bare
  address.

### Memory

- **Every array that owns memory is one block**, of any size the
  machine gives. A view may be over elements that do not lie together;
  nothing else is.
- **Memory taken as a routine runs is given back as it leaves**: built
  for a temporary array and an allocatable array of a routine, however
  it is left, `STOP` too. An array sized by an argument is to be the
  same. An allocatable that is kept, and one of a module, lives as long
  as its context. What a pointer was allocated is the program's to
  give back, and the context gives back what is left.
- **The translator gives back what a pointer was allocated only where
  it can prove nothing reaches it any more**, which no program can tell
  from its own memory left as it was: the value of a function that
  gives a pointer, on every path memory it allocated and kept nowhere
  else, once a plain assignment has copied it; and a local of a routine
  that is not kept, allocated and never pointed at by another, kept, or
  given to an argument that is a pointer, as the routine leaves. That is
  what the standard of 2003 has of an allocatable, where only what is
  proved is done. Anything else, and whatever cannot be told, is left as
  the reference compiler leaves it. What a function gives is told across
  projects in the summary, as what a procedure does with its arguments
  is. A setting may turn it off, and the run's result lists where it was
  done.
- **What a program provably does wrong with a pointer is refused when
  translating**, where the reference compiler compiles it, warns at most,
  and fails as it runs or corrupts memory without a word. A program that
  does it is not one of the language, so no program of it is refused;
  each is to be a row of [`VARIANCES.md`](../../VARIANCES.md) when it is
  built. A statement is refused only where the fault holds on every path
  that reaches it, the message naming the line that made the pointer
  point where it does; where any path could make it right, nothing is
  said, and the checked build is what looks. Those known:
  - `DEALLOCATE` of a pointer that points at what `ALLOCATE` did not
    give, a variable that is a `TARGET`;
  - `DEALLOCATE` of a pointer that points at part of what `ALLOCATE`
    gave, a section of it;
  - a pointer that outlives what it points at: a function that gives a
    pointer to a local of its own that is not kept, or a pointer that is
    kept, or of a module, set to point at one;
  - a read or a store through a pointer to what was given back by
    another pointer to it;
  - what was given back once given back again, by another pointer to it;
  - a pointer of a routine used before anything sets it, which the
    standard of 1990 leaves with no value at all.

  More may be found where the reference compiler warns; each is taken
  only where it is outright wrong.
- **A constant given to a procedure that stores into that argument on
  every path is refused when translating**, on the same terms: a literal,
  a named constant, or an element or the whole of a named constant that
  is an array. A program of the language never stores into a constant,
  and memory that is read-only is no guarantee of it: a constant's is
  read-only only in an image CoreCLR loads from a file, and under Mono or
  in a browser a store goes on with a changed constant, [*A character
  constant's address is taken as it
  stands*](../design/emitted-code.md#a-character-constants-address-is-taken-as-it-stands).
  A refusal is the same on every platform. What a procedure does with
  its arguments is worked out already, across projects too, but as what
  it may do, erring toward more; the stronger "stores into it on every
  path that returns" is to be worked out for this, and where it does not
  hold, or the procedure is one the translation cannot see, nothing is
  said. The message names the call and the store. It is to be a row of
  [`VARIANCES.md`](../../VARIANCES.md) when it is built.
- **The heap stays the native one** unless a host gives another. A heap
  of the collector's own arrays, pinned, with everything inside the
  managed world, is to be tried and measured, not assumed.
- **A value of a derived type is a structure in native memory**, laid
  out as the language says, and not an object of the collector. An
  object moves, and everything here is passed by an address that does
  not; a pointer of the language may point into the middle of a value,
  which a field of an object cannot hold; and what the collector holds
  is not counted for a context nor given back with it. Objects are for
  what a host is handed, over the translated layer.
- **Many small allocations** want a way of their own when a program has
  them, ten thousand nodes of a list: sizes in classes, each carved
  from blocks with a list of what was given back. To be measured first:
  the system's allocator behind the heap is good at small sizes, and
  what costs here is that a context keeps each block in a dictionary.
- **Later standards change nothing in how memory is held.** What a
  module keeps lies where kept variables and common blocks do. `BLOCK`
  and `DO CONCURRENT` take frames. Coarrays are a group of contexts,
  as `ROADMAP.md` says.
- **Sizes of two gigabytes and more.** The heap takes them. A span does
  not hold more than two thousand million elements, so what is built on
  spans works through a larger array in parts, or by addresses. To be
  shown by a test that allocates past four gigabytes and reads both
  ends, run by hand.
- **Alignment.** A large array may ask the heap for the alignment the
  widest registers want. A number in a common block may lie off its
  own, which the layout of the language requires.

### Speed, afterwards: the kernel

Exactness comes first, with plain loops. The platform's compiler does
not turn a loop over elements into one over several at once, and the
reference compiler does, so there is speed to be had, in the round for
speed that follows.

- **The kernel is the part of the runtime written for the processor's
  instructions over several elements at once.** Each of its routines
  does one thing over arrays, add two into a third, sum one, and has a
  scalar counterpart, one element at a time, that says what its result
  is.
- **Its rules.** A routine of it takes addresses and lengths, holds
  nothing and knows no context. Each is tested against its scalar
  counterpart, at every length around the width of a register, off its
  alignment, with values that are not numbers and with zeros of both
  signs. Nothing outside it uses the platform's hardware intrinsics.
  What compares text and what copies and fills short lengths belong in
  it by that, and are gathered there when it is made.
- **It has two kinds of arithmetic and its backends, all of them ours.**
  The scalar counterparts say what every result is, under each
  arithmetic, and are what the other backends are tested against; the
  tests call them whatever was chosen. Strict arithmetic is as fast as
  the rules above make it, with the scalar counterparts' bits, the
  textbook's. Fused arithmetic may change the last bits for speed and
  accuracy, a product and a sum in one rounding, a sum in several parts
  at once; it is to become the default once built and measured, and
  falls back where the processor lacks an instruction without changing
  its bits. [`optimization.md`](optimization.md) has the rule between
  the two, the fallback, and what compilers were measured to do. A
  native backend, which calls built
  libraries of the platform, may come after: it leaves what Fortrania
  is for, code that is managed throughout, so it is an extra of our
  own making, kept out of what is published unless asked for, with its
  binaries for each platform and their terms, and its results are not
  those set against the reference compiler. Nothing is taken from
  outside: no one else's kernel is loaded, and there is nothing to
  register.
  - **The choice may be a value that is read-only and static**, set once
    from the application's configuration before any translated code
    runs. The platform's compiler takes such a
    value for a constant, drops the branch on it and the arithmetic not
    taken, and writes the one taken in place. Declared as a switch of
    the platform's for features, the arithmetic not chosen is left out
    of an application that is trimmed or compiled ahead of time.
  - **So the choice of arithmetic is the process's and not a
    context's**, as built: two contexts of one process have one
    arithmetic, and a context says for itself only how near fused
    arithmetic comes and how wide the kernel's vectors are. The other
    way at hand, the using lines of a generated file, would have made
    it the translation's.
  - **What native code is good for is whole routines**, a product of
    matrices, and not one sum. So the kernel has those among what it
    does, which `MATMUL` and `DOT_PRODUCT` come to directly, and a
    translation of our own may say that a routine of the library it
    translates is one of them, the product of matrices of the linear
    algebra routines among them. That is said in our packages and by
    no one else.
- **It is our own, in the runtime, and nothing is referred to for it.**
  The platform's routines over spans are permissively licensed and may
  be drawn on, attributed. Ours take addresses and lengths of 64 bits,
  follow the language where it says which of two equal elements
  `MAXLOC` gives, and can take a stride.
- **It is written with the platform's vector types that are the same
  for every processor**, which the platform's compiler turns into what
  the processor has, so a new processor is served by a new version of
  the platform and not by us. Instructions of one processor are
  written only where a measurement shows much to gain.
- **What it gives against a plain loop:**
  - **Element by element**, sums, products, quotients, roots of single
    elements: the same bits.
  - **Over all elements**, a sum or a product of an array: the order of
    the additions is kept in strict arithmetic, so the same bits, and
    many elements are taken at once only where each is a sum of its
    own, as the elements of a product of matrices are. In fused
    arithmetic the order changes, to the one a level of nearness
    names: nearer the exact result, and the same bits on every machine,
    since an order takes nothing of the machine.
  - **Exponentials, logarithms and the like** are worked out one element
    at a time by the functions used for single numbers, and so are the
    same bits. Routines for several at once are much work and may
    differ in the last bit; they are not planned.
- **A short statement stays a plain loop**: a call the compiler cannot
  write in place costs more than three elements do. Where the line is,
  is to be measured for each routine; for the product of matrices there
  is none, a product of 3 by 3 through the kernel taking 1.2 of the
  time of the reference compiler's code written in line,
  [`docs/design/optimization.md`](../design/optimization.md).
- **Plain `DO` loops are served by it too.** The loops that take the
  time in the libraries counted are those of their innermost routines,
  written as FORTRAN 77 writes them. What sees that a loop is of the
  kind the kernel has a routine for is the same, wherever the loop came
  from.
- **To be measured before any of it is built**: how far those innermost
  routines are from the reference compiler's with its own loops over
  several elements.
- **An exact referee** for the comparisons, in the conformance tool:
  whole-number arithmetic of any size gives sums, products and dot
  products exactly, each rounded once; quotients and roots with a
  rounding step; and the rest wants a library of arbitrary precision,
  which the tool may refer to and the runtime may not.

## Free form: what is left

The reader of free form is built: [*Free form has a reader of its own,
which gives what the reader of fixed form gives*][]. Left:

- **Blanks that count, and keywords that are one word or two**, with a
  lexer of its own. A blank does not yet end a name or a keyword, which
  `VARIANCES.md` has as `free-form-blank-in-a-word`.

## Modules: what is still to build

A module of constants, a module with procedures, one name for several
procedures and a procedure inside another are built, each under its
heading in [`docs/design/language-90.md`](../design/language-90.md)
with what it still refuses by name. What follows is the design of the
rest, as a discussion of 2026-12-12 left it.

### What a module is

A module is a program unit that is never called. It is a place with a
name that holds constants, variables, types and procedures, and says of
each whether others may see it.

| | A subroutine or a function of FORTRAN 77 | A module |
|---|---|---|
| Holds | its own variables | constants, variables, types, interfaces, and procedures after `CONTAINS` |
| Reached | by its name, which is the program's, in a call | by `USE`, which brings its names in, all or those named, under other names where asked |
| The name of a procedure | one in the whole program | one in its module: two modules may each have a `SOLVE`, and a module one where the program has another |
| What is shared | arguments and common blocks | its variables: one of each in a program, for as long as it runs |
| What a caller knows of a procedure | its name, and takes the rest on trust | all of it, which is what an argument of assumed shape, one left out and one given by name rest on |

- **A procedure in a module sees the module's names**, and one inside
  another procedure sees that one's.
- **A module that uses another passes its names on** to whoever uses
  it, unless it says they are its own.

### What is still to be written in a module's class

A module is a class nested in its library's, made with the library,
and a constant, a procedure and one name for several are written in it
as the design has them. The rest is to be written so:

| In the module | Written as |
|---|---|
| A variable | storage the context holds, as a common block of the module's name would be |
| A derived type | a type nested in it |
| `PUBLIC` and `PRIVATE` | public and private |
| A submodule | another part of the class |

- **Its storage is taken and given its first values** in the step that
  does so for what units keep. No file counted has a variable of a
  module; they come with storage and first values as a common block
  has them.
- **A module is its project's and not its users'**: several libraries
  may use it, and all have the one of their context, as they have one
  of each library.
- **Procedures flattened into the library's class under longer names
  were weighed and left**: no character is free to join two names of
  the language, and types and what is private would have nowhere to
  be. Weighed again on 2026-12-12 as the code in the library's class
  with the module's class a face over it, which would spare the
  translator learning of two classes, and left again: what it would
  spare is what the features after this one need.

### What it stands on: containers

A procedure belongs to a container: a library is one, and each module
of it another. The procedures of a module are known by the module's
name, a dot and their own, and what is written for them goes into the
module's class, which stands inside its library's. The language nests
little, and to a fixed depth: a library, a module, a procedure and a
procedure inside it, four at most. What nests without end, `IF`, `DO`,
`BLOCK`, `ASSOCIATE`, holds names and never a procedure. Still to come
on it:

1. **What a module shows in the summary of its project grows with what
   a module holds.** Its constants, its procedures and its names for
   several are there:
   [*A module of constants is a class of them, nested in its library's,
   and a `USE` is the declaration of what it brings in*][].
   To come with what they are of: what may be left out of a call;
   operators that are defined, which choose by the arguments; procedures
   of a type and pointers to procedures, of the standard of 2003; and
   submodules, of 2008. That a caller knows a procedure takes an array
   with its shape is what the second step of the arrays needs.
2. **The names of a unit are a chain of scopes**: its own, then those
   of what it is in, then what it brings in, each with `ONLY` and its
   other names. A `USE` brings in constants and procedures today. The
   chain serves the variables and the types of a module seen from its
   procedures; a procedure inside another seeing that one's variables;
   and `ASSOCIATE` and `BLOCK`, which are scopes inside a unit.
3. **Each container holds what is kept for it**, as each unit has a
   block: the variables of a module, the types of a module nested in
   its class, types that extend one another and their procedures, and
   a name for C, as another public name of a container.

- **Not of this path**: the descriptor of an array as it is laid out,
  the lexer of free form, the preprocessor. The standards of 2018 and
  2023 add nothing to it.

## The C preprocessor: what is left

Its conditions, `#if` to `#endif`, with names a translation's settings
may define, are built: [*The conditions of the C preprocessor say which
lines of a file are read*][]. How much of the preprocessor is ours was
decided on 2026-12-12: what it does to choose lines, and nothing it
does to the lines chosen. Left to build of that:

- **The settings say it as the compilers do.** A section
  `"preprocessor"` of a source, with `"define"`, names and their
  numbers, and `"undefine"`, names taken away, in place of
  `"definitions"`; and on the command line `--define NAME`,
  `--define NAME=3` and `--undefine NAME`. What the translator
  defines itself comes first, then the settings, then the command
  line. The setting is not called for macros: nothing is replaced,
  and the word would say something is.
- **`#define` and `#undef` in a file**, for the conditions after
  them and for nothing else. A name defined as another name, or as
  an expression, is worked out when a condition asks, through as
  many names as it takes, and one that comes back to itself is
  refused.
- **`#include`**, for a file of such definitions.
- **`#error` and `#warning`**, as messages of the translation.
- **A name defined for the preprocessor that stands in a statement
  is refused.** Nothing is replaced in a line that is kept, so such
  a name left alone would be a variable no one declared, and the
  translation wrong with nothing said.
- **Not ours for now**: a name replaced in the lines kept, a name
  with arguments, and the operators that make text of an argument
  or join two. How those work differs between the two ways
  compilers run the preprocessor and between compilers. A file that
  needs them is given to the translator as its own compiler's
  preprocessor leaves it. To be looked at again, with two thoughts
  of 2026-12-12:
  - **A name whose value is the running machine's may be the
    translator's to write**, where it stands in a statement: the
    width of an address as the target language's own expression
    for it, which each writer of a language would spell its way. It
    would be an exception to refusing a defined name in a
    statement, for the names known to be such.
  - **Replacement is built whole or not at all.** If names are ever
    replaced in the lines kept, names with arguments and the
    operators come with it, as one preprocessor of the
    translator's own and no half of one.
- **The translator defines the names whose values hold wherever
  the translation runs, and no other.** A translation is made once
  and runs on any machine, so a name it defines is the same for all
  of them: `__FORTRANIA__`, and how wide the numbers are,
  `__SIZEOF_INT__`, `__SIZEOF_FLOAT__`, `__SIZEOF_DOUBLE__` and
  `__CHAR_BIT__`, which the types here fix. Not the order of bytes,
  which is the machine's, and a machine with the other order is
  among those to be run on; not the system or the processor; and
  not the width of an address until it is said whether a process of
  32 bits is one to run in. `"undefine"` takes any of them away,
  for a library that is to be told it is the reference compiler's:
  that one is undefined and that compiler's name defined.
- **What the compilers define, measured on one system**: the
  reference compiler its own name, how wide its numbers and an
  address are and the order of bytes, and nothing of the system or
  the processor; the second compiler its own name and those of the
  system and the processor, and neither width nor order. They
  agree on little but the line, the file and the date.
- **Conditions that are about the system, in one file.** The
  reference sources have a file for each system, and a unit read
  from the files of one system stands in for the unit of its name
  there, chosen as the program runs. A library that has every
  system in one file by conditions is served by the same: an entry
  of files for a system that names the same file again, with a
  `"preprocessor"` of its own. The file is read once for each, and
  a unit is written again only where the lines kept for it differ
  from those kept without. What is written is one and runs
  anywhere. A module is the same for every system, its constants
  being constants of one class.
- **A choice that is not about the system**, speed or threads, is
  made when translating: two builds are two translations.

[*A statement over arrays is written as the loops it stands for, before anything else looks at the unit*]: ../design/language-90.md#a-statement-over-arrays-is-written-as-the-loops-it-stands-for-before-anything-else-looks-at-the-unit
[*An allocatable array of a routine is an address, a record of it, and its bounds as variables*]: ../design/language-90.md#an-allocatable-array-of-a-routine-is-an-address-a-record-of-it-and-its-bounds-as-variables
[*Free form has a reader of its own, which gives what the reader of fixed form gives*]: ../design/source.md#free-form-has-a-reader-of-its-own-which-gives-what-the-reader-of-fixed-form-gives
[*The conditions of the C preprocessor say which lines of a file are read*]: ../design/source.md#the-conditions-of-the-c-preprocessor-say-which-lines-of-a-file-are-read
[*The routines of extended precision the largest library can call*]: product.md#the-routines-of-extended-precision-the-largest-library-can-call
[*A module of constants is a class of them, nested in its library's, and a `USE` is the declaration of what it brings in*]: ../design/language-90.md#a-module-of-constants-is-a-class-of-them-nested-in-its-librarys-and-a-use-is-the-declaration-of-what-it-brings-in
