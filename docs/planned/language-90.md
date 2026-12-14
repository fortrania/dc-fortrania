# Fortran 90: the designs to build from

The designs that Fortran 90 is built from, arrays first and free form and
modules after, and what the libraries still need of it. One of the parts of
what is planned, which [`PLANNED.md`](../../PLANNED.md) lists; what is built
of the same is in [`docs/design`](../design).

## What the libraries still need, counted

Eight libraries of the language's time stand for what a translator of
FORTRAN 77 is for, beside the reference sources. Each was translated,
the files refused set aside, and the rest translated again, until
nothing was refused: so that what the second stage of a translation
refuses is counted with what the first does.

| Library | Files | Refused | For what |
|---|---|---|---|
| BLAS | 147 | 0 | |
| LINPACK | 176 | 0 | |
| EISPACK | 75 | 0 | |
| FFTPACK | 50 | 0 | |
| MINPACK | 23 | 0 | |
| QUADPACK | 70 | 0 | |
| ODEPACK | 3 and 3, of 96 units each | 0 | |
| LAPACK | 2,038 | 0 | |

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
- **The largest library is more than its files in fixed form.** Those
  were refused 78 before `RECURSIVE`, declarations with two colons and
  local arrays sized by an argument were taken, 30 before assignments
  over arrays were, 20 before `MAXLOC` and `MAXVAL`, and 10 before
  temporary arrays, and none now. What it has besides, which a
  translation of it that runs wants:
  - **26 files in free form**, 18 of its own and 8 of the library of
    vector and matrix routines under it; all translate, the 4 that sum
    squares with a scale since modules have procedures, and give what
    the reference compiler's give for numbers plain, far apart in size
    and no number at all. With them every file of the library
    translates, and what is written for it as its own build puts it
    together, with the routines of vectors and matrices and those that
    tell the machine's numbers and without those that want the
    routines of extended precision, compiles: 2,097 program units. Its
    own test programs write what the reference compiler's write, line
    for line but for the time taken, in all 94 runs its build makes of
    them: the ten programs for linear equations, 2,903 units with the
    library, and the eight for eigenvalues, 2,537 units, over 84
    inputs. One count of tests differed in double complex, by a
    variable the library's release reads and never sets in one
    routine, which its later sources set: with that line added both
    give the same. The reference was built without optimisation, so
    nothing is said of speed yet.
    They are few and at the root:
    the routines that make a plane rotation and that sum squares with a
    scale are called from some 25 others in each precision, and the
    norm of a vector from 34. They take their constants from a module.
    So free form and a module of constants come next for it: *Free
    form and modules: the design to build from*.
  - **5 files for the C preprocessor**, which translate since its
    conditions are taken, and keep or drop lines by
    whether the build has threads of a standard for them. Lines kept
    where no name is defined are fixed form with one thread, which is
    what a context is. What is wanted is the conditions alone, `#if`
    to `#endif`, with names a translation's settings may define.
  - **Its routines of support**, 29 files in fixed form that say what
    the machine's numbers are, not yet given to the translator.
  - **Its own tests**, some 1,140 files with 70 of input, not tried.
    They are what says a translation of it is right, run beside the
    reference compiler's build as the reference sources' tests were.
- **Not counted yet**: SLATEC, a collection in the older styles, and
  the standards of fundamental astronomy of the IAU in FORTRAN 77,
  which come with a test program and the values expected, and whose
  terms say how what is derived from them may be named. Each one's
  terms are to be read before a translation of it is kept or handed
  out.

## Arrays of the next language: the design to build from

Not built yet, and the next thing to be built: before free form and
modules, since the largest library counted is refused for nothing else.
What follows is where discussions of 2026-12-11 and 2026-12-12 came out.

**What the largest library uses.** Its 30 files refused are eleven
routines in their precisions. What they do with arrays is of six kinds,
and none passes an array with its shape to another routine:

| What | As written | Routines |
|---|---|---|
| A section set to one value | `WORK(1:7) = 0`, `Z(1:N*2, K+1:NS) = ZERO` | 2 |
| A section set to an expression of sections | `Z(I:J, C) = Z(I:J, C) + Z(I:J, D)` | 1 |
| A whole array set to a section of two dimensions | `H = B(I-1:I, I-2:I)` | 1 |
| A column set to one element times a row | `A(K:L, M) = A(K, M) * Q(1, 1:N)` | 2 |
| One value from all of a section | `MAXLOC(WORK(N+J:2*N), 1)`, `MAXVAL(S(I:J))` | 3 |
| `TRANSFER` with an array constructor, as an argument | `TRANSFER(RWORK(1:2*N), (/ (ZERO, ZERO) /), N)` | 5 |

Few as they are, they have most of what the rest stands on:

- **Elements that do not lie together**, with no stride written: a row
  of an array kept by columns.
- **Two sides that overlap.** In the column set to an element times a
  row, the element is the first of the column. The language has the
  right side worked out before anything is stored.
- **A temporary**: what `TRANSFER` gives is passed to a routine, so it
  has to lie somewhere, and its size is known only as the call runs.
- **Shapes to be worked out**: `H` is two by three, and so is the
  section, whatever `I` is.

### The translator

- **What is fixed and what is not.** An array of Fortran 90 always has
  its type and its number of dimensions known when it is translated.
  What may be known only as it runs is its bounds, how far apart its
  elements lie where it is a section of another, and whether it is
  allocated at all.
- **Every expression has a shape when it is translated**: how many
  dimensions, and for each an expression for how many elements. A
  single value has none.
- **A statement over arrays is written as loops**, by one part of the
  translator, and needs no object of the runtime. That part asks each
  array in the statement for its element at a place in the loops, and
  knows nothing else of it. An array of FORTRAN 77 answers from its
  address and its bounds, a section from those of the array it is of,
  and an array that brings its shape with it from its descriptor. So
  what is added later is one more way to answer, and nothing about how
  the loops are written changes.
- **A single value in such a statement is read once, before the
  loops**, which is what the language says and what the column set to
  its own first element needs.
- **A temporary is made only where the two sides may overlap**, and for
  what a function gives. It is a buffer sized as the call begins, so
  where it lies is what `AutomaticBufferPlacement` says, and it is
  counted against what the call may take of the stack.
- **One value from all of an array** is loops written the same way.
  First `MAXLOC`, `MAXVAL`, `TRANSFER` and array constructors, which the
  largest library has; `SUM`, `MINLOC`, `DOT_PRODUCT` and the rest come
  the same way.
- **A section passed to a routine of FORTRAN 77** is its address where
  its elements lie together, and is copied in and out where they do
  not.
- **How a loop is written is decided in one place.** It writes the
  plain loop. *Speed*, below, is what that place is for later.

### The descriptor

- **One descriptor for every number of dimensions**, generic in the
  type of the element: the address of the data, the size of an
  element, how many dimensions there are, and after it in memory, for
  each dimension, a lower bound, an extent and a stride in bytes. It is
  passed by its address, as everything is. The data is not after it: a
  section is a descriptor of its own over memory another owns, and
  nothing is copied to make one. Built, with the allocatable array of a
  routine as its first use; `docs/design/language-90.md` has how.
- **A type for each number of dimensions, one to seven, is that
  descriptor with room for its dimensions**, and nothing else: what a
  routine declares, and what a procedure that takes an array of two
  dimensions can say it takes. Whatever works on an array of any rank
  takes the descriptor. Eight to fifteen come with the standard that
  has them.
- **A stride is in bytes** because the standard of 2018 has it so for
  C, and because the parts of an array of structures lie a whole
  structure apart, which is no whole number of their own size.
- **It is made only where an array has to bring its shape**: across a
  call to a procedure that takes an array of assumed shape, and for an
  allocatable array or a pointer. Inside a routine the translator knows
  the shape and writes loops.
- **It is designed with the loops and built after them**, so that the
  question the loops ask is one a descriptor can answer.
- **It can be given as the descriptor the standard of 2018 has for
  working with C**: it is laid out as that one is, the address, the
  size of an element and a version first, then the rank, the
  attribute and the type, then the dimensions. Each compiler chooses
  the sizes of what follows the first three, so a library another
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

### Shapes that do not agree

- **Known when translating**, both of them: the translator refuses the
  statement.
- **Known only as the program runs**: looked at in a checked build, as
  bounds are. The reference compiler does not look either unless asked.
  Otherwise the loops run over what the left side has.
- **What a host passes** cannot be looked at where it is a bare
  address.

### Memory

- **Every array that owns memory is one block**, of any size the
  machine gives. A view may be over elements that do not lie together;
  nothing else is.
- **Memory taken as a routine runs is given back as it leaves**: an
  array sized by an argument, a temporary, an allocatable that is not
  kept. The routine is written with a block that gives them back
  however it is left, `STOP` too, and only a routine that has such
  arrays. An allocatable that is kept, and one of a module, lives as
  long as its context. What a pointer was allocated is the program's
  to give back, and the context gives back what is left.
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

### Built in two steps

1. **Shapes, loops and the six kinds above**, for arrays of FORTRAN 77
   and sections of them. The largest library then translates whole, and
   is the test with programs of our own set against the reference
   compiler. Built: all six kinds, `DESIGN.md`, [*A statement over
   arrays is written as the loops it stands for, before anything else
   looks at the unit*][], and every file of the largest library in fixed
   form translates. Left of it:
   - **What is refused by name**: an assignment that a labelled `DO`
     ends at, a section given to a function of the program's, an array
     as a subscript, text read from the array stored to or kept in a
     temporary array, `MAXVAL` and its like over more than one
     dimension, of an expression of arrays or with a mask, `TRANSFER`
     with no size or of a single value, and an array worked out as an
     argument of a function.
   - **A section passed to a procedure**: its address where its
     elements lie together, and copied in and out through a temporary
     array where they do not.
   - **`SUM`, `PRODUCT`, `DOT_PRODUCT` and the rest** of the functions
     over arrays, which come as `MAXVAL` did.
2. **Descriptors**, with the least of the language that needs them: an
   argument of assumed shape, the `INTERFACE` block that tells a caller
   of it, and a local allocatable array. No library counted has these
   in fixed form, so the tests are programs of our own set against the
   reference compiler and the second, and the test programs of others
   where their terms allow.
   - **Built**: the descriptor, and the allocatable array of a routine
     with `ALLOCATE` and `DEALLOCATE`, which the test programs of the
     largest library need in 48 files.
   - **Left**: an argument of assumed shape and the `INTERFACE` block
     for it; an allocatable array that is kept, of a module, of text or
     an argument; `ALLOCATED`, and `SIZE` and the bounds asked of one;
     `ERRMSG=`; an assignment that allocates; and pointers.

### Speed, afterwards: the kernel

Exactness comes first, with plain loops. The platform's compiler does
not turn a loop over elements into one over several at once, and the
reference compiler does, so there is speed to be had, in the round for
speed that follows.

- **The kernel is the part of the runtime written for the processor's
  instructions over several elements at once.** Each of its routines
  does one thing over arrays, add two into a third, sum one, and has a
  plain counterpart that says what its result is.
- **Its rules.** A routine of it takes addresses and lengths, holds
  nothing and knows no context. Each is tested against its plain
  counterpart, at every length around the width of a register, off its
  alignment, with values that are not numbers and with zeros of both
  signs. Nothing outside it uses the platform's hardware intrinsics.
  What compares text and what copies and fills short lengths belong in
  it by that, and are gathered there when it is made.
- **It has tiers, all of them ours, and one is chosen as the process
  starts.** The standard one is the plain counterparts, which say what
  every result is and are what the others are tested against, each
  called by the tests whatever the process chose. The optimized one is
  what the rules above describe. A native one, which calls built
  libraries of the platform, may come after: it leaves what Fortrania
  is for, code that is managed throughout, so it is an extra of our
  own making, kept out of what is published unless asked for, with its
  binaries for each platform and their terms, and its results are not
  those set against the reference compiler. Nothing is taken from
  outside: no one else's kernel is loaded, and there is nothing to
  register.
  - **The choice is a value that is read-only and static**, set once
    from the application's configuration before any translated code
    runs. The platform's compiler takes such a
    value for a constant, drops the branch on it and the tiers not
    taken, and writes the one taken in place. Declared as a switch of
    the platform's for features, the tiers not chosen are left out of
    an application that is trimmed or compiled ahead of time.
  - **So the choice is the process's and not a context's**: two
    contexts of one process have one kernel.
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
  - **Over all elements**, a sum or a product of an array: not the same
    bits, since the order of the additions changes; usually nearer the
    exact result. The reference compiler keeps the order unless asked
    not to. So a setting of the context chooses, and a translation with
    the order kept is what is set against the reference compiler bit
    for bit. The sum is taken in a number of parts that is fixed,
    whatever the processor's registers hold, so that it is the same
    bits on every machine.
  - **Exponentials, logarithms and the like** are worked out one element
    at a time by the functions used for single numbers, and so are the
    same bits. Routines for several at once are much work and may
    differ in the last bit; they are not planned.
- **A short statement stays a plain loop**: a call the compiler cannot
  write in place costs more than three elements do. Where the line is,
  is to be measured.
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

The order from here: free form and what the largest library wants of
modules, *Free form and modules: the design to build from*; then the
second step above. `RECURSIVE`, `::` and a local array sized by an
argument were taken as extensions before.

## Free form and modules: the design to build from

Not built yet. It is what the largest library counted wants next:
26 of its files are in free form, and the routines in them are called
from the rest. What follows is where a discussion of 2026-12-12 came
out.

### What those files use

| What | As written | Where |
|---|---|---|
| Free form | `&` to go on, `!` for a comment, a statement from the first column | all |
| Kinds | `real(wp)`, `REAL(KIND=WP)`, `integer, parameter :: wp = kind(1.d0)`, `0.5_wp` | all |
| A module of named constants | `module LA_CONSTANTS`, some hundred of them | one file |
| `USE` with `ONLY` and other names | `use LA_CONSTANTS, only: wp=>dp, zero=>dzero` | 16 routines |
| The language's own module of kinds | `USE, INTRINSIC :: iso_fortran_env, only: real64` | 8 routines |
| Functions that ask about a type, in constants | `real(radix(0._wp), wp)**ceiling(...)`, `epsilon`, `huge` | the constants, 4 routines |
| `SELECT CASE` | `SELECT CASE ( WHTSVD )` | 8 routines |
| A module with procedures, one name for several, and procedures inside procedures | `module LA_XISNAN`, `interface LA_ISNAN`, `contains` | one file |

None has an allocatable array, a pointer, an argument of assumed
shape, a derived type or an expression of arrays: their arrays are
those of FORTRAN 77.

### Free form

- **A second reader of source, beside the one of fixed form**, that
  gives the same statements, so nothing after it changes. Which reads a
  file is told by the file's name, with a setting that says otherwise.
- **All of the form from the start**: `&` at a line's end and, where it
  is there, at the start of the next, inside a character constant too;
  `!` to the end of the line; a semicolon between statements of one
  line; blanks that count, and keywords that are one word or two.
- **A line may be as long as the standard of 2023 has it**, ten
  thousand characters, and a statement a million. In free form how long
  a line is changes nothing of what it means, where in fixed form what
  is past column 72 is no part of the statement. The reference compiler
  refuses a line past 132 unless asked: a variance, to be listed.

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

### A module is a class inside its library's

- **One class for each module, nested in the class of its library**, in
  a class that holds them all, as the program units have one. A
  property of the library, of the module's name, has the one made for
  the context. A property and a type of one name cannot be in one
  class, which is why the modules have a class to themselves.

  | In the module | Written as |
  |---|---|
  | A named constant | a constant of the class |
  | A variable | storage the context holds, as a common block of the module's name would be |
  | A procedure | a method of the class |
  | A derived type | a type nested in it |
  | One name for several procedures | methods of one name |
  | `PUBLIC` and `PRIVATE` | public and private |
  | `ONLY`, and another name | nothing as the program runs: the translator has resolved the names |
  | A submodule | another part of the class |

- **It is made when its library is**, with its storage taken and given
  its first values in the step that does so for what units keep. A
  module of constants alone has nothing to make and is a static class.
- **A module is its project's and not its users'**: several libraries
  may use it, and all have the one of their context, as they have one
  of each library.
- **Calls**: from the library into the module through the property's
  field, from the module into the library through the library it was
  made with, and inside the module as any call is. That a call through
  the field costs nothing that shows is to be measured when procedures
  of modules are built.
- **Procedures flattened into the library's class under longer names
  were weighed and left**: no character is free to join two names of
  the language, and types and what is private would have nowhere to
  be. Weighed again on 2026-12-12 as the code in the library's class
  with the module's class a face over it, which would spare the
  translator learning of two classes, and left again: what it would
  spare is what the features after this one need.

### What it stands on: containers

A procedure is known to the translator by its name alone, and every
method it writes is of the one class of its library. Both stop holding
with modules, and what replaces them is one thing: **a procedure
belongs to a container.** A library is one, and each module of it
another.

- **The language nests little, and to a fixed depth.** A module holds
  procedures, a procedure holds procedures of its own after `CONTAINS`,
  and such a one holds none: so a library, a module, a procedure and a
  procedure inside it, four at most. A module is not in a module and a
  type is not defined in a type. A submodule of a submodule is more of
  one module, as a class has parts. What nests without end, `IF`,
  `DO`, `BLOCK`, `ASSOCIATE`, holds names and never a procedure.

Three things are built on it, each for what is wanted now and shaped
for what comes after:

1. **A procedure is known by its container and its name**, in the
   catalogue, in the summary of its project and where it is called,
   with all a caller is told of it: the types of its arguments, their
   shapes, what is read and written, what may be left out. It serves
   procedures of modules now; then one name for several procedures and
   operators that are defined, which choose by the arguments;
   procedures inside procedures; procedures of a type and pointers to
   procedures, of the standard of 2003; and submodules, of 2008. That a
   caller knows a procedure takes an array with its shape is what the
   second step of the arrays needs.
2. **The names of a unit are a chain of scopes**: its own, then those
   of what it is in, then what it brings in, each with `ONLY` and its
   other names. A `USE` copies constants into the unit now, which
   serves constants and nothing else. The chain serves the variables
   and the types of a module seen from its procedures; a procedure
   inside another seeing that one's variables; and `ASSOCIATE` and
   `BLOCK`, which are scopes inside a unit.
3. **What is written goes into a container, and each pass works over
   all the containers of a library.** One rule says how code of one
   container reaches a procedure of another: in its own, by its name;
   from a library into a module, through the field that holds the
   module; from a module into its library, through the library it was
   made with. It serves the types of a module nested in its class; the
   variables of a module, a block of what is kept for each container
   as each unit has one; types that extend one another and their
   procedures; and a name for C, as another public name of a
   container.

Besides, as before: **what a module shows is in the summary of its
project**, and **modules are read first**, which is built.

- **Not of this path**: the descriptor of an array as it is laid out,
  the lexer of free form, the preprocessor. The standards of 2018 and
  2023 add nothing to it.

### The order it is built in

1. **The reader of free form.** Built: `DESIGN.md`, [*Free form has a
   reader of its own, which gives what the reader of fixed form gives*][].
   The 26 files are read, and are refused for what follows here.
2. **Kinds**: `KIND=` in a declaration, `kind`, `selected_real_kind`,
   and a kind after a constant. Each is a type there is: reals of four
   and of eight bytes, and the whole number. A kind there is no type
   for is refused. Built: `DESIGN.md`, [*A kind is written as the type
   it names, before the names of the unit are gathered*][]. The library of
   vector and matrix routines translates whole with it, its 8 files in
   free form among its 155 units.
3. **`SELECT CASE`**. Built, as a block `IF`: `DESIGN.md`, [*A `SELECT
   CASE` is written as the block `IF` it stands for*][].
4. **A module of constants, and `USE`**: the first of the design above.
   It needs the scopes, the summary and the order of reading at their
   least, and nothing of storage or procedures. The language's own
   module of kinds is such a module, made by the translator. Built:
   `DESIGN.md`, [*A module of constants is a class of them, nested in
   its library's, and a `USE` is the declaration of what it brings in*][].
   Of the 26 files in free form 22 translate with it. Left of it:
   - **What a module shows, in the summary of its project.** A module
     is found among the sources translated together. A project that is
     not translated again and is read from its summary shows none yet.
   - **A setting for the constants the target language has no constant
     for.** A complex value brought in from a module is written where
     it is used. A setting, as the one for the block of text is, is to
     have the unit read the module's field instead, for whoever wants
     the two to stay one and takes the read for it; and where the value
     is written, a note beside it is to name the constant.
   - **What happens where a program stores through text that is a
     constant** is to be looked at before translated code is given the
     bytes of the assembly, which the system keeps from being written.
5. **Lines for the C preprocessor that keep or drop others**, `#if` to
   `#endif`, with names a translation's settings may define. Built:
   `DESIGN.md`, [*The conditions of the C preprocessor say which lines
   of a file are read*][]. The 5 files of the largest library that have
   them translate. How much of the preprocessor is ours was decided on
   2026-12-12: what it does to choose lines, and nothing it does to
   the lines chosen. Left to build of that:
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
6. **Modules with procedures**, one name for several, and procedures
   inside procedures. One file of the largest library wants them, for
   four of its routines; the routines of the same names in fixed form
   do not serve those, which name the module. In four changes:
   1. **Containers, with nothing written otherwise.** A library is the
      only one. It is right when what is written for the largest
      library and for the tests is the same to the byte before and
      after. Built, and smaller than feared: a file's class may stand
      inside others, and a reference to another class may say how it is
      reached. The translator writes several classes for one project
      already, one for each source, which share a region of the arena
      and call one another through a field, and a procedure is known
      there by its source and its name. So a module with procedures is
      to be one more such class, made by its library.
   2. **A module as a container**: its class with one made for the
      context, `CONTAINS`, its procedures, and calls both ways. What a
      call through the field costs is measured here. Built, and
      otherwise than first drawn: the procedures of a module stay
      among those of its library's source, each known by the module's
      name, a dot and its own, and only what is written goes into the
      module's class. So the catalogue, the calls and the arena's
      layout serve as they are, and a library and a module of it may
      each have a procedure of one name. `docs/design/language-90.md`
      has how it is built. A loop of two hundred million calls of a small function
      takes the same time, within what this machine's runs differ by,
      through a module's field as inside the library. Left for the
      rest of modules: a function of a module that gives text, a
      common block named in a procedure of a module, a procedure of a
      module passed as an argument, and the module's procedures in the
      summary a project is referred to by.
   3. **One name for several procedures**, chosen by the types of the
      arguments. Built, for a block in a module that names procedures
      of the module; `docs/design/language-90.md` has how. Left: a block
      without a name,
      which describes procedures of other units; an argument given
      under a name; and such a name passed on as an argument.
   4. **A procedure inside another** that names none of that one's
      variables; one that does is refused until the chain of scopes
      has variables. Built: it is written as a procedure beside the
      one it stood in; `docs/design/language-90.md` has how. Left: one
      that names a
      variable or a constant of the unit it stands in, one that gives
      text, and one inside a main program without a name; and such a
      procedure is a public method under its made name, where a
      private one would do.

- **The variables of a module are not of this round.** No file counted
  has one. They come with the rest of modules, with storage and first
  values as a common block has them.
- **Each of the six is a change by itself**, tested by programs of our
  own set against the reference compiler, and by the files of the
  largest library it opens.

[*A `SELECT CASE` is written as the block `IF` it stands for*]: ../design/language-90.md#a-select-case-is-written-as-the-block-if-it-stands-for
[*A kind is written as the type it names, before the names of the unit are gathered*]: ../design/language-90.md#a-kind-is-written-as-the-type-it-names-before-the-names-of-the-unit-are-gathered
[*A module of constants is a class of them, nested in its library's, and a `USE` is the declaration of what it brings in*]: ../design/language-90.md#a-module-of-constants-is-a-class-of-them-nested-in-its-librarys-and-a-use-is-the-declaration-of-what-it-brings-in
[*A statement over arrays is written as the loops it stands for, before anything else looks at the unit*]: ../design/language-90.md#a-statement-over-arrays-is-written-as-the-loops-it-stands-for-before-anything-else-looks-at-the-unit
[*Free form has a reader of its own, which gives what the reader of fixed form gives*]: ../design/source.md#free-form-has-a-reader-of-its-own-which-gives-what-the-reader-of-fixed-form-gives
[*The conditions of the C preprocessor say which lines of a file are read*]: ../design/source.md#the-conditions-of-the-c-preprocessor-say-which-lines-of-a-file-are-read
