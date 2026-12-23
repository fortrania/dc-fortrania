# Benchmarks: a driver, shims, and sets of cases

How the kernel, and later whole programs, are to be timed and checked
against others: one driver that knows nothing of what it runs, a small
program around each contender, and cases kept as data. One of the parts
of what is planned, which [`PLANNED.md`](../../PLANNED.md) lists.
Built of it: the driver, the lines a shim speaks, the Fortran shim of
`MATMUL` as the reference compiler builds it, a shim that calls the
runtime's kernel, the second compiler and three libraries where a
machine has them, the referee and how near each contender comes to it,
a run held against one that was kept, and five sets,
[`tools/benchmarking`](../../tools/benchmarking/README.md). The rest
is not. What it is to replace is the timing done by hand for [`docs/design/optimization.md`, *Where the kernel stands
beside compilers and
libraries*](../design/optimization.md#where-the-kernel-stands-beside-compilers-and-libraries).

## Why one of our own

- **The machines measured on are not steady.** The clock of the one the
  kernel was tuned on moved by up to two times between runs, and only
  figures taken close together, in turn, held. A tool that runs one
  command's runs and then the next's brings that back.
- **No tool found takes separate programs in turn.** Those that time
  commands run each command's runs one after another and see nothing
  inside a process; those that take their runs in turn are one
  language's, in one process. Looked up, 2026-12.
- **Two defects were found by timing shapes nobody had looked at**, rows
  that fill no vector and rows that half fill one: a scan over sizes,
  kept and run again, is what finds the next.

## The parts, and their names

- **A suite** is one subject, `matmul` the first. A new subject is a
  folder, and no change to the driver.
- **A contender** is one program and what it is run with: its command,
  how it is built, its environment, which league it is in and what it
  supports.
- **A shim** is the small program around a contender, which takes cases
  and gives results in the forms below.
- **A case** is its parameters, `[3, 4, 5]`, a type, and the kind of its
  data with a seed.
- **A set** is a list of cases under a name, or scans that give them.
- **A preset** is how a run is taken: which sets, how many rounds, how
  long a case may take. `quick` and `full` to begin with.
- **The driver** reads a suite, builds what has changed, runs the
  contenders in turn, and writes what they gave. The command is
  `benchmark`, a verb after it: `run`, `compare` against a run that was
  kept, `report` for tables.

## The driver

- **It knows nothing of matrices**, nor of Fortrania: a case's
  parameters are numbers and words it hands on.
- **Rounds, and the order within a round drawn afresh.** Each contender
  takes each case once a round. A figure is a ratio of two contenders
  within a round, and what is reported of it is over the rounds: the
  median, the least, and how far the rounds spread.
- **Every contender on one processor.** They work in turn and never at
  once, so one serves them all and stays awake and at speed from one to
  the next. Left to the system, a shim that had waited its turn woke on
  a processor that had slept: the reference against itself came to
  between three quarters and twice its own time, and kept to one
  processor to between 0.9 and 1.05.
- **The driver off that processor's core, and a disturbed round set
  aside.** The other thread of a core shares its caches: a neighbour
  busy there took two to three times as long out of a copy, on the
  machine measured, and little out of arithmetic alone. So the driver
  keeps itself off every processor of the core the contenders are on,
  as the system says which those are; and a round in which a contender
  took half as long again as its median of the case is set aside
  before the ratios are taken, with how many were. What a host puts on
  a virtual machine's core is not the driver's to say, which is why
  the second is there. Built; a run says where it was timed.
- **A contender against itself in every run.** If that ratio is not
  near one, the run says so before it says anything else, and what the
  spread of it is sets how small a difference may be called one.
- **It reads along a scan.** A contender's own time of a case is set
  against its times of the cases either side, within one round, and
  what is a quarter more or a fifth less is said; and where its result
  stops having the reference's bits. Built, and what it was built
  for: a contender's time against the reference's has the reference's
  own steps in it, and its fastest times of two cases, taken minutes
  apart, have the machine's. On its first run it showed the reference
  compiler's dips where its rows fill its vectors; that the compiler
  writes a product in line while the three sizes multiply to no more
  than 30 cubed, where its bits part from strict arithmetic's; and
  that the kernel is a third slower between 16 and 128 a side where
  the columns of the first matrix do not start on a line of the cache,
  [`docs/planned/optimization.md`](optimization.md).
- **It stops when the ratios have settled**, within a tolerance, or
  when the rounds or the time given are used up.
- **Everything in a suite's file may be overridden on the command
  line**: the preset, the sets, the contenders, the rounds, the time;
  and cases may be chosen by a pattern. A quick run after a change to
  the kernel is to take well under a minute.
- **It builds a contender only when its sources changed.**
- **It writes down the machine with every run**: the processor, its
  vectors, the system, the commit of each contender. Never the
  machine's name nor a user's, so that a run may be published as it is.
- **Each measurement is a record**, with the times of every repetition
  kept, in a file of the driver's own form; other forms are written
  from it where a tool wants them.

## A shim, and how the driver speaks to it

- **A shim stays running and is spoken to by lines**: the driver writes
  a case on a line and reads a line back. So contenders are taken in
  turn case by case, and none pays for being started or warmed more
  than once.
- **The shim times its own work**, and gives nanoseconds and how many
  repetitions they were of: starting a process and making the data are
  far more than a small product.
- **A shim does not judge itself.** It gives its result's bits, or a
  hash of them where they are many, and a checksum of the data it
  worked on.
- **A program that speaks no lines is timed from outside**, a run of it
  at a time, in turn as the rest: for whole programs, which run long
  enough for that to be fair.
- **A shim may be in any language.** Those of Fortran all begin from
  one source, and a contender is a way of building it: `matmul.f90`,
  which uses the language's `MATMUL`, for Fortrania's translation, for
  each compiler, and for a compiler told to hand `MATMUL` to a library;
  and `gemm.f90`, which calls a library's routine, for each library.
- **The kernel has a shim of its own, in C#**, which calls it through a
  context as translated code does. The lines, the timing, the generator
  and the checksums it takes from the driver, which has one of each for
  whatever is written in C#, so that a shim is its data and the thing
  it times; its tests hold them to what the Fortran shim gives. Whether
  shims in other languages want the like, a file each includes, is not
  known until there are two in one language. It is what goes with
  the kernel to the kernel's own repository.
- **`matmul.f90` is not translated yet.** It is written without what it
  knew the translator has not, arguments of the command line and files
  of stream access, and met three things more:
  [`FEATURES.md`](../../FEATURES.md) has each as not yet. Whole numbers
  of 64 bits, which its generator, its clock and its checksums are in;
  a procedure inside the program that uses the program's constants,
  for its kinds; and `TRANSFER` of one value. They are the
  translator's to take, the file as it is being their test, and the
  translated shim is then a contender beside the kernel's own: what
  the two differ by is what the translation adds.

## Data

- **A case's data has a kind and a seed**, and a set says which
  generator makes it. A set is taken by the contenders that have its
  generator: one that has not is left out of it, and the run says so.
- **A shim makes large data itself, from the seed**: the two matrices
  of a product of 512 by 510 by 8,192 are 67 megabytes, and a set of
  such would be gigabytes kept. The generator for sets that Fortran
  takes part in is one every language works out alike without a
  number wrapping round: 48,271 times the last value, modulo two to
  the 31st less one.
- **The driver makes what only it can, as files**, for small cases:
  data built to a condition number wants an exact sum to build it. For
  Fortran they are unformatted sequential files.
- **The checksum is the proof**: every contender's is compared, however
  the data came to be.
- **Kinds to begin with**: values of one size; values over many powers
  of two; and for nearness the ones the literature has, a dot product
  built to a condition number after Ogita, Rump and Oishi, a wave whose
  halves cancel, a few large values among small ones, signs in turn
  over the whole range, and what is no number at the first, the middle
  and the last place.

## Sets, to begin with

- **`quick`**: a dozen cases that reach every routine, for after every
  change.
- **`families`**: each of the three sizes either small or taken over a
  range, the seven ways that gives, as the BLIS project's tests of
  small matrices have them: 6, 8 and 4 for small, and ranges to 400,
  800 and 6,400 by how many sizes are large.
- **`ladder`**: every size from 1 to 64 and then every fourth, which is
  what finds rows and columns that fill no vector.
- **`odd`**: sizes that are multiples of no vector's width, as codes of
  chemistry have them, and the shapes that found a defect here.
- **`sections`**: the same shapes as whole arrays, as a block of a
  taller array, with every other row of either matrix or of both, and
  with the rows backwards. Built. Its first run, one run on one
  machine: the reference compiler takes six to seven times as long
  over a product of 100 or 256 a side where the rows of either matrix
  lie apart, so that the kernel takes a tenth to a twentieth of its
  time there where it takes a half to four fifths of whole arrays; a
  block of a taller array costs neither anything to speak of; and a
  matrix by one vector whose rows lie apart takes the kernel two and
  a half to three times its time of the whole, which the plan of the
  kernel has already.
- **The second compiler and three libraries are contenders**, where a
  machine has them. Built: the Fortran shim's product is three lines
  included from one folder or another, the language's or a library's
  routine, so every such contender is still the one file; and what a
  machine has is a name in braces, of a local file the repository
  ignores. Their first runs, on one machine that was not quiet:
  - **Rows that lie apart cost the libraries nothing to speak of at
    100 and 256 a side**, where the compiler brings them together
    before the call: they and the kernel take a twentieth to a tenth
    of the reference compiler's time there.
  - **The second compiler's own product is the slowest of all on any
    section**, eight to ten times the reference compiler's time on a
    block of a taller array, where on whole arrays it is level.
  - **A matrix by one vector whose rows lie apart**, the kernel's weak
    case, is the libraries' worse one: two and a half to six times
    the reference compiler's time, where the kernel takes about its
    time.
  - **The checksums found two faults of the harness's own**: the
    second compiler, left to round as it likes, made other data of the
    same seed, and its shim is now built to round as written; and a
    section of 256 rows it brings together on the stack ended the
    program, and goes to the heap.
- **`large`**, and **`accuracy`**.
- **A scan is one line**: each size is given or follows the range.

## Nearness

- **The referee is a contender**, a shim that gives each value of a
  case correctly rounded: for `matmul`, each sum kept as one whole
  number of as many digits as it needs, and rounded once to the case's
  type. So the driver wants nothing of what a case is here either. It
  asks each contender for the values of its result, a line each, the
  bits of a double; and counts how far each is from the referee's in
  steps of the type from one value to the next. Built.
- **What it showed first**, of sums of 8 to 5,000 products of values
  over forty powers of two, in both precisions: the highest level of
  fused arithmetic gave the value correctly rounded for every element
  of every case; the levels below it and the reference compiler were
  some steps off in the mean and up to hundreds at the farthest, in
  the order of the levels where the sums are long.
- **Still to build**: data that cancels to a condition number asked
  for, which only the driver can make and so is handed to the shims;
  cases whose truth is known by how they were built, so that a fault
  the referee shares with a contender shows; and the report against
  the condition number the data came to, as a median over a set with
  its spread.

## What is kept, and what is published

- **Runs and the runs kept to compare against stay on the machine**, in
  a folder the repository ignores.
- **What is published is chosen**: tables written by `report` from a
  run picked for it, into the design.

## Other machines

- **A workflow started by hand**, with the preset and the sets as what
  it is given, and a limit of time: never on a change, nor by a clock.
- **A hosted runner's figures are ratios within a job and no more.** A
  runner has four cores, 16 gigabytes and 14 of disk; its time moves by
  a few parts in a hundred to a fifth from run to run, and one name is
  given machines of several makes. What may be called a difference
  there is what the contender against itself allows.
- **Compilers and libraries are installed by the workflow** and never
  kept in a repository. Whether their terms allow each use is read in
  the licence that comes with each, before a figure is published.

## Where it lives

`tools/benchmarking`, one component: the driver, named
`Dracocephalum.Benchmarking` as it is no part of Fortrania, with its
tests; `suites/matmul` with the suite's file, its sets and its shims;
and the folder of results, ignored. It goes with the kernel to the
kernel's own repository, [`ROADMAP.md`](../../ROADMAP.md), where the
suites of whole Fortran programs are to be as well: their cases stay
what they are, and a contender is how a program is built.

It stands beside [`tools/benchmarks`](../../tools/benchmarks/README.md)
and does not replace it. That one sets ways of writing one thing
against each other inside one process of the platform, which is how a
choice in the runtime or the emitter is decided; this one sets whole
programs against each other, whatever they are written in. That one
is a harness too, and is to come under the same name later: how, as
a suite of this driver's or a part beside it, is not decided.

## In order

1. A contender built only where its sources changed.
2. The kinds of data for nearness that the driver makes, and the
   report by condition number.
3. A build of the BLIS library that has no cost of its own to every
   call, which the one at hand has: a third of a millisecond and more,
   whatever the sizes. Until then its times of small products say
   nothing of the library.
4. Tables for the design, written by `report` from a run picked for
   it. Runs are kept and compared: `compare` is built.
5. A contender that takes no part in some cases, said in the suite:
   the referee in the largest, a library with no single precision.
   Such a case is a dash in a run and not a failure.
6. Each contender held to its level's ceiling in a run of nearness,
   by the referee's sums.
7. The workflow.
