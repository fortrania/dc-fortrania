# Ideas

What someone thought of and nobody has decided belongs to the product. An
entry promises nothing: it may turn out not to be worth doing, and says
what would settle it where that is known. One that is taken up moves to
[`PLANNED.md`](PLANNED.md) or [`TODO.md`](TODO.md), and leaves this file
in the change that takes it up.

## Reals of more than double precision as types of their own

**`REAL(10)` and `REAL(16)`, and the complex values made of them, are
refused today**, as any kind with no type is: [*A kind is written as
the type it names, before the names of the unit are gathered*][]. .NET
has no floating-point type wider than `double`, so the translator has
nothing to write them as. Sooner or later a source will need them.

- **`REAL(16)` is IEEE quadruple precision** under the reference
  compiler, computed in software. A type of our own would have to give
  the same bits to give the same results: a pair of `double` values
  carries about as many digits but rounds otherwise.
- **`REAL(10)` is the 80-bit format of the x87 unit**, which only
  machines of that family have; the reference compiler has no such kind
  on others.
- **One arithmetic in software could serve both.** The two formats have
  one sign, an exponent of 15 bits with one bias, and differ in the
  digits kept: 64 bits with the leading one stored for `REAL(10)`, 113
  with it implied for `REAL(16)`. An engine that holds the digits in an
  integer of 128 bits, works a result out exactly with a bit for what
  was dropped, and rounds once to the width asked, gives each kind's
  own bits in addition, subtraction, multiplication, division and
  square root; only how a value is stored, and where the smallest
  numbers begin to lose digits, are a kind's own.
  - **`REAL(10)` is not `REAL(16)` cut down.** A result rounded to 113
    bits and then to 64 is rounded twice, and differs from one rounded
    once in rare cases: rounding twice is safe only where the wider
    kind has two bits more than twice the narrower's digits, 130 here.
    And the bytes are not one another's: a value is converted between
    the two, never read as the other.
  - **A value of `REAL(10)` would take 16 bytes everywhere**, of which
    10 are used, as the reference compiler stores it on processors of
    64 bits; it takes 12 on those of 32. One size keeps files and
    storage shared by name the same in every build of a program.
  - **The functions beyond those five are software in every case**:
    the x87 unit's own are neither near enough nor the same from one
    processor to the next, and the reference compiler does not use
    them either.
- **The x87 unit itself, where there is one, as a backend.** Far
  fetched. A small native library for the x64 architecture, written in
  assembly since the routines are a few instructions each and one
  widely used compiler has no type of 80 bits, could take `REAL(10)`'s
  arithmetic where it is found, the software staying the definition
  and the tests holding one to the other, as the kernel's backends are
  held.
  - **One call for each operation gains little**: the way out of
    managed code and the loading and storing of values of 10 bytes
    cost about what the software does. A whole loop in one call, a sum
    of products or a product of matrices, is where it would gain.
  - **It has no vectors and no fused operation**, eight registers, and
    a setting for its precision that one platform starts a thread
    with at 53 bits, which each routine would have to set.
  - **A runtime handed out as source has none of it.**
- **Fused arithmetic for `REAL(10)`, in software alone.** Far fetched.
  The product of two values of 64 digits is exact in 128 bits, so
  adding to it and rounding once is no more work than rounding twice:
  the software could give the nearer result fused arithmetic gives
  doubles, which the x87 unit cannot.
- **It would share its type with what is planned for wider
  precision**: [*An extended-precision variant*][] and [*The routines of
  extended precision the largest library can call*][].
- **What would settle it**: a library worth translating that declares
  them, and a measure of what a software type costs beside the reference
  compiler's.

## How what a compiler is told maps onto Fortrania's settings

**A guide for whoever comes from a compiler of the language**: what is
done with gfortran, Intel's ifx or LLVM's flang, and what does the same
here. Where `USE` finds a module (`-I` and the files of modules; the run's
projects, their summaries and `imports`); names for the preprocessor (`-D`
and `-U`; `definitions`); folders to include from (`-I`; `includes`); the
standard (`-std=`; the settings planned for it); whole numbers of 64 bits
by default (`-fdefault-integer-8`, `-i8`; a setting proposed); libraries
built apart (static or loaded as the program runs, and the order they are
linked in; projects and references); and a global name two of them have
(an error of the linker, or a call that silently reaches the first loaded;
refused, or chosen by `imports`).

- **It is of the tools, and not of the language.** What translated code
  does otherwise than the reference compiler, where the language leaves it
  to a compiler, is [`VARIANCES.md`](VARIANCES.md)'s, which sets a second
  compiler against it already; this would say how a build is made.
- **What would settle it**: the review of the documents, booked after the
  largest library runs, which is to sort what each document holds; and the
  settings for the standard, without which the table has holes.
- **Taken up, it takes with it the rows of `VARIANCES.md` that are of the
  tools**, such as two modules of one name in two projects, in one change:
  until then they stand there, as every difference from the reference
  compiler does.

## A character set for the processor a program was written on, EBCDIC among them

**A program from an IBM mainframe may count on EBCDIC**: on
`ICHAR('A')` being 193, or on lower case sorting before upper case and
letters before digits. Here it behaves as on an ASCII machine, as it does
under the reference compiler on Linux: [*Where a program differs by
platform*][] has the rule. Moving such programs to .NET is a real use,
and a setting could give them their own answers.

- **Text in memory stays ASCII**, and so do the constants in the image and
  their block. Only what the standard leaves to the processor follows the
  setting: `CHAR`, `ICHAR`, and the order `.LT.` and its like put two
  values in. `ACHAR`, `IACHAR`, `LLT` and its like are ASCII on every
  processor, and stay so.
- **It is the context's to say**, as a property of the machine the
  program takes itself to run on, decided when it runs: ASCII unless set.
  The context holds a pointer to its table of characters, which is the
  runtime's table in the image for ASCII and for any set whose every byte
  decodes to itself.
- **.NET supplies the code pages**: `CodePagesEncodingProvider` has IBM037,
  IBM500, IBM01047 and the national ones, in managed code on every system.
  Measured on .NET 10, each of those decodes its 256 bytes to 256
  different characters of Latin-1, so the two tables, code to byte and
  byte to code, are derived from it when the context is made, and kept
  once for each code page. A page that is not a permutation of Latin-1,
  IBM01140 with its euro sign, is refused by name, or given a character
  for the one byte that has none. .NET numbers the German page 20273 and
  not IBM's 273, so names are taken as well as numbers.
- **What it costs**: `CHAR` reads the context's pointer; `ICHAR`, today the
  byte itself, becomes a lookup in a table that is the identity for ASCII,
  which is to be measured on the largest library before it is built; and
  an EBCDIC context compares through the table, where ASCII keeps its
  path.
- **A table built is writable memory**, as Mono's constants are, where
  the runtime's own is read-only in an image CoreCLR loads: a program that
  stores through `CHAR`'s result would change it for every later call. A
  program of the language never does, and the table is not protected: a
  page of its own made read-only by the system would hold on some
  platforms and not on others, WebAssembly having no such thing, and a
  protection that cannot be promised everywhere is not offered. What a
  program provably stores into a constant is for the translator to
  refuse: [*Memory*][] of the plan for Fortran 90.
- **Files are the other half**: a program from a mainframe comes with
  files in EBCDIC. That is an encoding of the connection, converted where
  the program reads and writes as `CONVERT=` turns the byte order, through
  the same tables, and some would want it without the rest.
- **What would settle it**: someone with such a program.

## A plan made for the machine it runs on, by a tool a host calls

**What times a machine is a tool of ours for now, run apart**: it makes
and tries the entries the kernel's planner holds, and the library times
nothing, [`docs/planned/planner.md`](docs/planned/planner.md). **It could also be
something a host calls when it wants to**, on the machine its program
runs on.

- **It would take the universal plan and put into it what it found of
  the machine**: what the model works out from the topology, and what
  only timing shows, how many sums must be under way to keep the
  processor busy, or whether vectors of 512 bits pay. What it gives is
  a plan, as a value.
- **The host then makes its context with that plan.** Nothing is timed
  unless the host asks, and never while a product is worked out: the
  timing is the host's own act, done once, and a context is still fixed
  for its life.
- **Left to itself it changes speed alone**, so the plan stays static
  and ordered. Asked to choose what changes an order too, the depth of
  a block or the count of lanes, it gives a dynamic plan resolved for
  that machine: static again, and another than the universal one.
- **A plan can then be written out and read**: what a context came to,
  as the file the plan has, to look at, to set two machines side by
  side, and to give to another. A command that prints the plan a
  context would take on this machine, and why, each value as it was
  found and as it was taken, the entry that matched or the platform's
  preference followed, is the smallest part of this and of use without
  the rest: it is what a report that a machine is slow would bring.
- **What would settle it**: the plan's file built; then someone whose
  machine the model and the list of entries serve badly.

## A mode that relaxes the order a program wrote

Code as written keeps its order, always: it is what a translation is
held to, and within it nothing is held back,
[`docs/planned/optimization.md`, *Choosing the arithmetic, and what
runs it*](docs/planned/optimization.md#choosing-the-arithmetic-and-what-runs-it).
The idea is a mode a program asks for, in which that is given up as
other compilers give it up unless told not to.

- **What it would allow**: a product and a sum the program wrote joined
  into one rounding; and a loop that sums, handed to the kernel, taken
  in the order of the kernel's level and not the order written.
- **The second would be a choice as a program runs**, with nothing
  translated again: a loop handed to the kernel is a call, and which
  order the call takes is the kernel's to be told. The first is written
  into the code.
- **What it would gain is a single sum.** A sum taken in the order
  written waits on its own last addition, and no vector shortens it;
  many sums at once, a product of matrices, gain without it.
- **It would make of the translator one more compiler of its kind.**
  What sets it apart is that it does not do this.
- **What would settle it**: a program whose time is in single sums and
  whose results are not held to a reference; and the loops handed to
  the kernel, which are planned and not built.

[*A kind is written as the type it names, before the names of the unit are gathered*]: docs/design/language-90.md#a-kind-is-written-as-the-type-it-names-before-the-names-of-the-unit-are-gathered
[*An extended-precision variant*]: docs/planned/product.md#an-extended-precision-variant
[*The routines of extended precision the largest library can call*]: docs/planned/product.md#the-routines-of-extended-precision-the-largest-library-can-call
[*Where a program differs by platform*]: docs/rules/portability.md#where-a-program-differs-by-platform
[*Memory*]: docs/planned/language-90.md#memory
