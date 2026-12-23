# The planner: what is planned

What chooses how a routine of the kernel is worked out on a machine, and
the plans it works to. One of the parts of what is planned, which
[`PLANNED.md`](../../PLANNED.md) lists, parted from
[`optimization.md`](optimization.md), which has the two kinds of
arithmetic, the levels and the orders a plan is made of, and what was
measured. What is built of it is in
[`docs/design/optimization.md`](../design/optimization.md).

The design that follows, for the routines bound by arithmetic first:
`MATMUL`, and the routines of the third level of BLAS in the libraries
translated, which are where a translation of LAPACK spends its time.
Built for `MATMUL`: BLIS's loops with blocks of fixed sizes, packing of
both matrices, and micro-kernels written by `tools/microkernels` from the
runtime's list of shapes, taken above a size fixed for each kind of
vector, [`docs/design/optimization.md`, *A large product is packed and
taken by
micro-kernels*](../design/optimization.md#a-large-product-is-packed-and-taken-by-micro-kernels).
Left: the topology, plans worked out from it and kept in a file,
threads, buffers each thread keeps, shapes for other processors, and
the routines of BLAS.

| Routines | Bound by | What they take |
|---|---|---|
| `MATMUL`; products of matrices, triangular solves and updates of rank k in the libraries translated | arithmetic: n³ operations over n² values | micro-kernels, packing, blocks for the caches, threads |
| `SUM`, `DOT_PRODUCT`, norms, each element by itself, the first and second levels of BLAS | memory: n operations over n values | routines that call nothing; enough sums under way, under fused arithmetic, for one sum; threads, for more of memory's speed; packing gains nothing |
| `TRANSPOSE`, sections with a step, `PACK`, `RESHAPE` | how memory is read | blocks for the cache, gathers and scatters; no arithmetic |

## What a plan is made from

- **A plan has two parts, and only one of them changes bits.** The
  order of a sum, `SummationOrder`, follows the level and the lengths
  and nothing of the machine: [*How near fused arithmetic comes: a
  level, and an order for each
  sum*](optimization.md#how-near-fused-arithmetic-comes-a-level-and-an-order-for-each-sum).
  The rest follows the machine and changes speed alone: the tile, the
  heights of the blocks, whether a matrix is packed, how a loop is
  written out, and the threads. So a plan mistaken in its second part
  is slow and never wrong, and that part may be set by a user.
- **The topology is what the machine has, found once**: the vector
  instructions and widths the platform reports; the cores and the
  threads of each core; the sizes of the caches, how many ways each
  has, and which threads share one, which the platform does not report:
  on the x64 architecture the processor is asked itself, by the
  platform's `X86Base.CpuId`, on every system; elsewhere the operating
  system is, `GetLogicalProcessorInformationEx` on Windows,
  `/sys/devices/system/cpu` on Linux, `sysctl` on macOS. What a virtual
  machine reports is kept within bounds. Later the nodes of memory of a
  machine of several processors, and devices beside the processor. The
  word is that of hwloc, Portable Hardware Locality.
- **The sizes by which a copy onto lines of the cache is planned are
  the planner's.** They are three numbers fixed in the kernel, each of
  the caches of the one machine measured: a matrix of twice the first
  cache, 64 kilobytes; a column of eight lines; and 96 columns of the
  product in fused arithmetic, 128 in strict, which is what a line
  costs to copy through the second cache against what a vector costs
  to multiply and add. A first cache of 48 kilobytes or 64, a second
  of a quarter of a megabyte or two, and vectors of 256 bits or 128,
  of which half the reads and a quarter are of two lines and not all,
  each move where the copy pays. Until then the copy is planned for
  vectors of 512 bits alone, which is where a probe on hosted machines
  found anything to gain, on two processors of Intel's; one of AMD's
  that has such vectors was among those that gained nothing, so the
  width is not the whole of it, and the maker is the planner's to
  know. To be worked out from the topology with the other sizes, and
  measured on the kinds of machine at hand:
  [`docs/design/optimization.md`, *A first matrix read where it lies
  is copied onto lines of the cache, where that
  pays*](../design/optimization.md#a-first-matrix-read-where-it-lies-is-copied-onto-lines-of-the-cache-where-that-pays).
- **What hosted machines report was tried**, by a probe on runners of
  Linux, Windows and macOS on 2026-12-20, each a virtual machine of
  four threads or three:

  | Processor | Family and model | Vectors of 512 bits | Second cache, a core | Last cache, as reported |
  |---|---|---|---|---|
  | Intel Xeon Gold 6230, the machine measured on | 6, 85 | has them, and the platform prefers narrower | 1 MB | 27.5 MB |
  | Intel Xeon Platinum 8370C | 6, 106 | has them, preferred | 1.25 MB | 48 MB |
  | Intel Xeon Platinum 8573C | 6, 207 | has them, preferred | 2 MB | 260 MB |
  | Intel Xeon 6975P-C | 6, 173 | has them, preferred | 2 MB | 480 MB |
  | AMD EPYC 7763 | 25, 1 | has none | 512 KB | 32 MB |
  | AMD EPYC 9V74 | 25, 17 | has them, preferred | 1 MB | 32 MB |
  | Arm Neoverse-N2, part `0xd49` | from the system | 128 bits alone | 1 MB | 128 MB under Linux, none under Windows |
  | Apple M1 | from the system | 128 bits alone | 12 MB, of three cores | none |

  - **A processor of the x86 family says all of it itself**, and its
    family and model told every generation met apart.
  - **The platform preferred vectors of 512 bits on every processor
    that has them but the one measured on.** So where it does not, that
    marks a generation, as the entries of the list take it.
  - **The last cache is the whole processor's, and a virtual machine
    has a few of its threads**: 480 MB reported to four threads. The
    model cannot take it as its own, and how much of it a machine has
    is not reported; the second cache, a core's own, is what it can
    count on.
  - **How many threads share a cache is surer from the system**: the
    processor gives the most that could, 16 where the system said 4,
    and on one runner said nothing of its threads at all.
  - **A processor of Arm says nothing of itself to a program**; the
    system gives its caches and which core it is, the same part under
    Linux and under Windows, and the two disagreed on that core's last
    cache. Apple's gives sizes by a command, and lines of 128 bytes
    where every other has 64.
- **What of a machine the planner goes by, and when**:

  | What | For | Found |
  |---|---|---|
  | The widest vector, and the fused operation | which loops are run | yes |
  | The registers | how large a tile stays in them | yes, by the instructions |
  | The first two caches and the length of a line | the sizes of the blocks | yes |
  | The size of a page | a product slowed where its columns lay a whole number of pages apart | yes |
  | Whether vectors of 512 bits pay | 512 bits or 256 | no: an entry, and else the platform's preference |
  | An instruction that is slow | a store under a mask, say | no: an entry |
  | The threads of a core, with threads | two on one core share its units and its caches, so a product wants one of them | yes, from the system |
  | Which threads share a cache, with threads | where threads go, and how large what they share may be | from the system; the last cache not on a virtual machine |
  | Cores of more than one kind, with threads | each kind has its caches, and may have its vectors | yes |
  | The nodes of memory, later | a thread's values kept near it | from the system |

  Not gone by: the speed of a clock, the list of every instruction,
  how a processor reads ahead. None changes a choice.
- **The sizes come from what the machine reports, and a name only
  where that is not enough**: the first of these four that has them.
  - **A setting**, of the process and later of `fortrania.json`, which
    a tool that times the machine once may write, so that nothing is
    timed as a program runs. It is also how what no processor reports
    is found for a machine nobody has met: how many sums must be under
    way to keep it busy, say.
  - **The model, from the topology found**: the sizes of the blocks
    from the caches, with a margin on their sizes, since what is not
    known is there, threads that share a cache or a virtual machine;
    and the tile from the registers and the width of a vector. What a
    processor reports of itself is surer than a table of names, and a
    processor not yet made is served without a line being added.
  - **A short list of what the model gets wrong**, by a processor's
    family and model as it numbers them, and by the text of its name
    only where there is no number. For what is not reported:
    - **How many units a processor has for fused operations of 512
      bits**, which BLIS reads from the name.
    - **Whether its clock slows under vectors of 512 bits.**
    - **An instruction it has and is slow at**: a store under a mask, a
      gather, vectors of 512 bits worked as two halves.
    - **Which core of Arm it is**, which the platform does not say and
      the operating system does.

    Each entry is checked before it is written, against the maker's
    own documents or a measurement, and says which.
  - **An entry holds what is to be done, and not a fact of the
    processor**: that vectors of 512 bits are taken on a kind, and not
    that it has two units for them. Decided.
    - **The count itself is not needed.** Of units for fused operations
      of 512 bits a processor of the x86 family has one or two, and all
      that follows from it is whether such vectors pay: with two, twice
      the work of 256 bits in a step; with one, about the same, and a
      slower clock besides on some.
    - **Nor does it say how many sums to keep under way.** It said
      eight for the machine measured on, which wanted 24. The registers
      bound a tile, which are found; and more sums under way than a
      processor needs cost little where fewer cost much, so a tile is
      made generous, on a processor of Arm with two such units as with
      four.
    - **A choice is tried by one measurement**, the two ways in turn in
      one process, where a fact would have to be looked up; and it
      holds for a processor that is like no other so far.
    - **The reason is written beside it**, and is what a plan's
      provenance gives.
  - **Whether vectors of 512 bits are taken: by an entry of that list
    where one matches, and else by the platform's preference.**
    Decided. The kernel as built takes them wherever the processor has
    them, and is to change to this.
    - **The platform's preference is the safe side**: it prefers
      narrower vectors on the processors it knows to slow their clock
      under 512 bits, a list others keep. A host that set the
      preference by hand shows the same, so it is followed, and not
      read as a fact of the processor.
    - **An entry that matches wins over it**, and what the platform
      says is then not asked: for a kind of processor that was
      measured.
    - **An entry is for a kind and not for a product.** A generation is
      known by the family and model the processor reports, and within
      one whether vectors of 512 bits pay goes by the tier in its name,
      which one pattern takes.
    - **The first entry** is Intel's servers of the generations of
      Skylake, Cascade Lake and Cooper Lake whose name says Platinum,
      or Gold of the six thousands: two units, so 512 bits. Measured on
      one of them, where a large fused product took 1.7 times the
      reference compiler's time in the vectors the platform prefers and
      0.7 in those of 512 bits; taken on for the rest of that tier. The
      others of those generations, of one unit, have no entry and
      follow the platform to 256 bits. The rule by the name is BLIS's,
      attributed. Before it is written in code, the family and model
      are confirmed from the maker's documents, and which processors
      the platform prefers narrower vectors on from its source.
    - **Where the name is hidden**, as a virtual machine may hide it,
      no entry matches and the platform is followed.
    - **What times a machine is a tool for making an entry and trying
      the model, and never the library's way**: the library holds
      entries.
    - **It changes speed alone**, and a host's own setting of the most
      bits a vector may have is over all of it.
  - **Sizes that are safe anywhere**, and a small tile, where nothing
    is known, as BLIS's `generic` configuration is.

  **The tables of BLIS and of OpenBLAS are what the model is tried
  against, and not where the sizes come from**: given a processor's
  caches the model is to come to their sizes for it, as BLIS's authors
  found a model does, and where it does not, that is an entry for the
  list or a fault in the model. Both are under licences that allow
  taking from them, attributed, and what the list takes from them is
  so marked. BLIS's sizes for the processor measured on were what the
  measurements of [`optimization.md`](optimization.md) came to of
  themselves.

  **The list grows as it is asked for.** Until someone reports that a
  machine is slow, it is served by the model, and by the safe sizes
  where the model has nothing to go on. What the makers publish of
  each series of processors may fill an entry, with care, since such
  pages are easily misread; a machine at hand is better.

  BLIS chooses a configuration by the processor's features, newest
  first, takes `generic`, written in C, where none fits, and lets
  `BLIS_ARCH_TYPE` force one; its sizes can be changed only by a
  program, through its context. A file a user writes is what it lacks.
- **The planner chooses a plan for a routine and its sizes**, from the
  topology, as FFTW's planner does for a transform: the micro-kernel,
  the sizes of the blocks, whether to pack, how many threads, and later
  the processor or a device. A plan is worked out, not timed: BLIS
  showed that sizes of blocks worked out from the caches' come to what a
  search finds, "Analytical modeling is enough for high-performance
  BLIS" (Low and others, 2016). An environment variable may set any of
  it, for an experiment.
- **The loops are BLIS's**: the product's columns in blocks for the
  largest cache, the shared dimension in blocks for the next, the rows
  in blocks for the first; a block of each matrix packed into panels;
  and the micro-kernel over a tile of the product held in registers:
  as built, in vectors of 512 bits, 4 vectors of rows by 6 columns for
  strict arithmetic, and 2 by 14 with blocks of 256 of the shared
  dimension for a sum taken in an order. A small first matrix is read
  where it lies.
- **Micro-kernels are code, a few shapes made in advance**, each a
  routine that calls nothing, chosen as the plan is made by a type
  argument, as the arithmetic is; the platform's compiler builds each
  for the processor it runs on, which is what the reference compiler's
  copies for each kind of processor are for. Sizes of blocks and the
  number of threads are numbers, read once and kept `readonly`. The
  length of a part is a number too, a bound of a loop, so that one
  micro-kernel serves every order of its kind.
- **What the platform's compiler makes of a micro-kernel is checked.**
  The kernel has no assembly: one source serves every processor the
  platform has vectors for, which is far less to keep than a library
  with a kernel written by hand for each. In return it leans on that
  compiler. So a test reads the code written for each micro-kernel and
  fails where the innermost loop touches the stack; a system or an
  architecture where that is not yet checked takes a smaller tile; and
  64-bit ARM, whose fused operation can take one element of a register
  and needs no value spread over one, is to have a form of its own.
- **Writing a loop out, asking memory ahead, and stores that pass the
  caches by are choices of a plan**, kept though none gained anything on
  the one processor measured: narrower cores, and many threads sharing
  memory, are where they are expected to pay.
- **The kernel leans on nothing else of the runtime**: its routines
  take spans, pointers and a plan, and know nothing of an array of the
  language or of a context, which the runtime's routines for `MATMUL`
  hand over. It is to be of use outside a translation some day:
  [`ROADMAP.md`](../../ROADMAP.md), *Beside the stages*.
- **Strict arithmetic keeps its bits under all of it**: packing moves
  values, blocks and threads divide the product by its elements, and
  its micro-kernel adds each block's products to the element's sum so
  far, in order. Fused arithmetic sums a block from nothing and adds it,
  in the order its level chooses.

## Threads, memory, and what a context says

- **Threads are the process's to say: `FORTRANIA_KernelThreadCount`**, or
  `Fortrania.KernelThreadCount` in the application's settings, read
  once: 0, the default, for every core, any other number for that many;
  taken by a product large enough to pay for them. They divide the
  product's columns or rows, so that no count of threads changes a bit.
  A small product of long sums, which rows and columns cannot divide
  enough, may have its sums divided into blocks, each thread taking
  whole blocks and the blocks gathered in an order fixed beforehand, a
  tree say, at the cost of a buffer the product's size for each thread:
  the same bits again, whatever the count. Decided: a process has one
  budget of threads, and the outermost use takes it, the images of a
  coarray before the iterations of a `DO CONCURRENT` and those before
  the kernel, so that a product worked out inside either takes one
  thread. Whether the threads
  of one core count as one is settled when they are built; a host that
  runs many contexts at once may want 1. A test of another setting than
  its project's runs in a process of its own.
- **The kernel takes no memory of its own: its workspace is the
  caller's to bring**, as a routine of LAPACK is asked how much it wants
  and then given it. Built for the product of matrices, a context taking
  the workspace from its heap and keeping it, [`docs/design/optimization.md`,
  *The kernel's workspace is the caller's, and a context takes it from
  its heap*](../design/optimization.md#the-kernels-workspace-is-the-callers-and-a-context-takes-it-from-its-heap).
  With threads, an area of it for each. To be looked at: a heap that
  pools blocks, which the heap does not offer yet; a workspace small
  enough taken from the arena of a call's buffers; and a library asking
  for its arena's first block large enough to hold it, where the sizes
  are known as it is translated.

## Kernels and plans, and what each promises

- **A context is to say which kernel works for it, and how, when it is
  made.** How is built for the level of fused arithmetic and the most
  bits of a vector, `docs/design/optimization.md`; which kernel is
  booked, and not built: no interface is written until a second
  kernel, or the kernel's moving to a library of its own, gives it a
  shape.
  - **Fixed for the context's life**: the kernel, the level of fused
    arithmetic for the kernel's routines, the threads, and what of the
    topology a host overrides. Whoever wants another makes another
    context. So everything is checked once, as the context is made, and
    a combination that cannot hold is refused there.
  - **The kernel is a collaborator of the context's**, as its clock, its
    heap and its files are, the built one where none is given: a host
    might give one that calls another library of linear algebra, or one
    that works on a device beside the processor. Since generated code
    reaches the kernel through the context alone, it is one call that
    changes.
  - **The arithmetic stays the program's two, and a kernel says what it
    promises**, on a ladder of four, in the table below.
  - **There is no strict kernel that is unrated**: strict arithmetic is
    a definition and not a quality, and a kernel gives its bits or is
    not strict.
  - **Strict arithmetic asks a strict kernel; fused arithmetic asks an
    ordered one, and for now takes no other.** Floored and unrated
    kernels are left room for and not supported: a floored one would be
    taken where a host does not ask for one result everywhere, and an
    unrated one only where the host says in so many words that it takes
    that kernel's own nearness. What a device or another library gives
    is then a matter of which rung it stands on, and never of what it
    is.
  - **A context's arithmetic is not the process's to split**: generated
    code has the process's choice written into it. A context's own level
    is for the kernel's routines.

| A kernel that is | Promises | As |
|---|---|---|
| Strict | The textbook's bits | The built kernel under strict arithmetic |
| Ordered | The bits of the `SummationOrder` it is given, so a level's nearness too, and one result wherever it runs | The built kernel under fused arithmetic; a kernel for a device written to the same orders |
| Floored | A level's nearness, and no bits | One that reorders as it likes, for threads say, and is tested to the floor |
| Unrated | Nothing | Another library, taken as it is |

- **A level promises its floor, and a plan promises bits.** Decided,
  and to replace the rungs above for the built kernel as the plan
  becomes a thing a context holds: an ordered kernel is then one that
  works to a plan, and the plan says which bits.
  - **A plan is a table of orders**: for an arithmetic, which order a
    sum takes by its length, and by the product's rows and columns
    where the table says so. Whoever works to one plan gets one result,
    on any machine and in any version.
  - **The plan a level comes to is built in, and is the same on every
    machine** within one version: its choices are by constants, a
    number of rows below which a sum is taken another way, and never by
    what the machine has. A later version may give a level another
    plan, and that breaks no promise; who wants one result across
    versions keeps the plan in a file, below.
  - **Choosing by the rows and columns as well as the length** lets a
    product of few elements take its sums in several at once, as the
    libraries it is set beside do, where one after another waits on the
    arithmetic. A product then need not give the bits its parts give
    worked out apart, across such a constant. A plan that chooses by
    the length alone is to be had by asking, for whoever divides a
    product among machines and joins the parts.
  - **A plan tuned to the machine is asked for, for now**: the depth of
    a block by its caches, say. It is to become what a context takes
    unless told otherwise, as it is in other libraries, once plans can
    be saved and given to every machine that is to agree.
  - **The way of taking a sum that the built plans use is tuned to its
    limit all the same**, so that whoever keeps to a plan that chooses
    by length alone pays as little as that can cost.
  - **The tests keep a plan in a file as what they hold results to**,
    and the pipeline can then run other plans beside it.
- **A plan is static or dynamic, and its promise is the least any of
  its routes can reach.** Decided. Static and dynamic say what a plan
  is; strict, ordered, floored and unrated say what it promises, in the
  table below.
  - **What a machine has is of two sets.** One changes the order of a
    sum where a library lets it: the depth of a block, taken by the
    caches; how many sums are under way along a sum, taken by the width
    of a vector or by how many the processor works on at once. The
    other changes speed alone: the tile, the heights of the blocks of
    rows and of columns, where packing begins and where the plain loops
    end, the threads over rows and columns.
  - **A static plan follows the second set and never the first**: its
    orders are chosen by the level and the product's shape, by
    constants. So it is ordered, one result wherever it is worked to.
    The plan a level comes to, built in, is static, and is the one
    every machine shares: the universal plan.
  - **A dynamic plan has an order chosen by the first set**, each
    choice held to the level's floor. So it is floored: as near as the
    level asks, and not the same on two machines that choose apart.
    More plans built in, for kinds of processor, are dynamic plans, and
    are asked for, as above.
  - **A dynamic plan resolved on a machine is a static one**: what that
    machine came to, with nothing left to choose. Saved and given to
    every machine that is to agree, it is ordered again.
  - **A plan that sends any work to a kernel that promises nothing is
    unrated**, static or dynamic: a device's library or another
    library of linear algebra taken as it is. A static plan to which
    such a route is added becomes unrated by it.
  - **The promise is said for each routine as well as for the whole**,
    so that a plan may send the product of matrices to another library
    and keep its sums ordered, and a host may ask for an order of the
    routines it holds results by without refusing the rest.
  - **Strict arithmetic's plan has no order to choose**, so it is
    always static: the textbook's order, the arithmetic named, and what
    changes speed alone. It may take the depth of a block from the
    caches, since its sum is one from end to end whatever the blocks. A
    route to a kernel that does not give the textbook's bits is
    refused.
  - **A context says what it will take, and a plan that promises less
    is refused as the context is made.**

| A plan that is | Holds | Promises |
|---|---|---|
| Strict's | No order to choose | The textbook's bits |
| Static | Orders by the level and the shape, by constants; every route to a kernel that works to them | Ordered: one result wherever it is worked to |
| Dynamic | An order chosen by what the machine has, each choice held to the floor | Floored: the level's nearness, and no bits until it is resolved |
| Either, with a route to a kernel that promises nothing | A device or another library taken as it is | Unrated, for the routines that route takes |

- **The routes are to be learnt from the libraries that have them.**
  Booked. What gains most in those libraries is which way a product of
  a shape is taken, and little of it is the order: on large products
  their order is the furthest of those measured, and the kernel's time
  behind them is in its packing and its loops.
  - **BLIS and OpenBLAS keep a table for each kind of processor**, a
    tile and the sizes of the blocks, and a few sizes below which a
    product goes another way; both under licences that allow taking
    them, attributed. MKL is known from outside alone, by its results
    and its times.
  - **What OpenBLAS's entry to a product of matrices goes by**, read in
    its source, in the order it asks:
    - **A product of one row or of one column goes to its routine for a
      matrix by a vector**; where the processor has no tuned one, only
      if the vector's elements lie together.
    - **A small product goes to kernels that pack nothing**, where a
      function written for the kind of processor permits: for Intel's
      Skylake with vectors of 512 bits, in double precision, up to a
      hundred each way in rows by columns by products; with the first
      matrix transposed only for a product of 1,200 elements at most
      and sums of 32 products at least.
    - **Threads are by how much there is to do**: one up to 262,144
      products, which is 64 each way; then one more for as much again,
      up to all there are. Two processors of Arm have a ladder of
      their own, measured. A matrix by a vector stays on one thread
      below 460,800 elements.
    - **All else goes to its packed blocks**, whose sizes are constants
      for each kind of processor, 512 rows by 256 products for that
      one, the outermost alone worked out from the cache.
  - **What that says to the kernel**:
    - **The steps are the kernel's own**, thin products, then small by
      how much there is, then packing; the kernel has a column by a row
      beside, which OpenBLAS gives to its small kernels.
    - **Its small kernels reach far further**: a hundred each way where
      the kernel's plain loops end at 16 strict and 24 fused, its small
      tiles take over, and packing begins near 192. At 16 and at 24
      each way OpenBLAS takes half the kernel's time, and larger small
      tiles are booked for it, `docs/planned/optimization.md`.
    - **Its numbers are choices measured for a kind of processor** and
      not worked out from what the processor has, which is what an
      entry of the kernel's holds too.
    - **About 64 each way for each thread** is where to begin when the
      kernel has threads.
    - **It goes by how much there is and not by the shape**, the thin
      products apart; and by nothing that concerns the order of a sum,
      so it speaks to what changes speed alone.
  - **How good their routes are is to be judged by a race over a grid
    of shapes**, each contender's order found by its bits against the
    kernel's codes, as BLIS's and MKL's were. Where the kernel is
    behind, a loop is written or a route changed, and the boundaries
    become constants of the universal plan. The plan stays a few rules
    and not a grid, so that it has no holes.
  - **What carries over to code the platform's compiler writes**: the
    sizes of the blocks well, being the caches'; a tile as a candidate,
    to be taken only where the compiler is seen to keep its sums in
    registers; the sizes at which a product goes another way least,
    being what a call and a loop cost, which are the kernel's own.
  - **Of what changes an order there, the universal plan takes none**:
    the depth of a block stays the order's, and a count of lanes is a
    constant, eight lanes being one vector of 512 bits, two of 256 or
    four of 128. What that costs on a processor that would have chosen
    otherwise is to be measured there, and is what a dynamic plan is
    for.
  - **A processor's entry says how far it is known**: its bits held,
    by the probe; its speed measured, on such a processor; or taken
    from another library's table and not measured. Measured so far is
    one kind alone, Intel's Cascade Lake with two units for fused
    operations of 512 bits; those of that generation with one unit are
    another entry, as BLIS has them, which takes its tables for
    vectors of 256 bits there.

- **A plan has rules and routes, and the planner has policies.**
  Booked as the words to keep.
  - **A rule** says what is taken when something holds, and what it
    takes is an order or **a route** to a kernel. A static plan's rules
    ask of the level and the shape; a dynamic plan's may ask of the
    machine as well, and working those out on a machine leaves a static
    plan. Nothing more is needed for either.
  - **A policy** is what the planner itself goes by, the same for every
    plan and written in code: an entry that matches wins and the
    platform is trusted otherwise; a field of the topology that is set
    overrides what is found and can only narrow; one budget of threads,
    the outermost taking it; a plan that promises less than the context
    takes is refused. A context of the runtime has policies in the same
    sense.
  - **A plan is said of two things**, as it is in FFTW: what is made
    for one product from its sizes, and the rules it is made from. The
    second is called the plan's file, or the universal plan, wherever
    the two could be taken for one another.
- **What other libraries call these**, as their documents have them:

| Here | Elsewhere |
|---|---|
| Planner, plan | FFTW: planner, plan |
| The file of a plan | FFTW: wisdom, what its planner found on a machine, kept; BLIS: a configuration and its context, the sizes and kernels for a kind of processor |
| Kernel, micro-kernel, packing, panels | BLIS and OpenBLAS: the same |
| Tile | BLIS: the register blocksizes; OpenBLAS: unroll |
| A block's depth, height and width | BLIS: the cache blocksizes; OpenBLAS: `GEMM_Q`, `GEMM_P`, `GEMM_R` |
| Backend, and the width of its vectors | oneMKL: a code path; BLIS: a sub-configuration; OpenBLAS: a core |
| Route, rule | OpenBLAS: a function that permits its small kernels; BLIS: thresholds, and a tree of the loops |
| Topology | hwloc: topology |
| Entries by family and model | BLIS: its registry of configurations; OpenBLAS: its table from the processor's identity to a core |
| Levels | oneMKL's vector mathematics: modes of accuracy |
| Promises | oneMKL: conditional numerical reproducibility; nothing has the three grades |
| Workspace | LAPACK: `WORK` |

- **FFTW's wisdom is not the word for a plan's file.** Wisdom records
  what was fastest on a machine, and plans that differ give results
  that differ; a plan here says what it promises of the bits, which is
  the part with no name elsewhere.

## The file of a plan

- **A context's plan is to be saved to a file, and taken from one.**
  Booked, and not built. For a result that is to be the same wherever
  it is worked out: on another machine, or in every process and on
  every machine that share one piece of work, each given the file one
  of them wrote. What a context saves is static: what it resolved.
  - **The file holds what was decided, and never the setting it was
    decided from.** A context set to `Medium` writes the orders
    `Medium` came to there, by their codes, and for which lengths of
    sum; the arithmetic; and whatever else of the plan changes a bit.
    A level's name is not in it: a later version may give a level
    another order, and an order's code is the same bits in every
    version.
  - **A context made from the file does what the file says, however
    slowly**: speed is not its concern, and what changes speed alone,
    the width of a vector, the tile, the threads, is the machine's as
    ever. Where a file has any of it, that is in a part of its own,
    which changes no bit.
  - **The file is made to take more than it holds at first.**
    - **A part for each kernel**, with its kind and what it promises:
      the processor's first; a device's or another library's later.
    - **Each part says whether it changes bits or speed alone.** A part
      a reader does not know is refused where it changes bits and
      passed over where it changes speed alone, so that an older
      version reads a newer file safely.
    - **Rules in order, the first that holds taken, and a last one that
      always holds**: conditions on the rows, the columns and the
      length of a sum, and in a dynamic plan on the machine. No shape
      is left without a rule.
    - **Routes between kernels**: which takes which routine, and from
      what size.
    - **By routine**, the product of matrices first, so that a sum and
      a dot product are added without another format.
    - **The file says which plan it is**, static or dynamic, and its
      promise, which the reader works out again and does not take on
      trust.
    - **A part for the topology, which may be left out**: the devices
      of a machine, the processor one of them, each with what the
      kernel plans by. For the processor: the widths of vector it has
      and the one the platform prefers, whether it has the fused
      operation, each cache's size, the length of its lines and how
      many threads share it, the cores and the threads of each, and the
      size of a page of memory. The threads of a core and those that
      share a cache are taken from the system first and from the
      processor to try them by, a hosted machine having shown the
      processor to say too much or nothing. A part
      for a kernel names the device it works on. The universal plan
      has no such part, being of no machine; it changes speed alone.
    - **Every field of it may be left out, and is then found on the
      machine. One that is set is over what is found**, and what a
      machine must have can only be narrowed: a count of cores or a
      widest vector set lower is a limit, as the most bits of a vector
      is already, and set higher is brought down to what is there. A
      cache's size is taken as given, and a wrong one is only slow.
      A count of cores is under the process's budget of threads, the
      lesser of the two taken.
    - **Only what the kernel plans by, or may come to plan by, is
      written there**: no speed of a clock, no list of every
      instruction, nothing of the system that changes no choice.
    - **A part for provenance, which the kernel never reads**: where
      the plan came from, for whoever reads the file. The processor's
      name, family, model and stepping as the machine that wrote it
      reported them; which entry of the list matched, or that the
      platform's preference was followed; the versions of the tool and
      of the library; and when, if that is wanted. An entry is matched
      by what the machine at work reports and never by what a file
      says, since a file given to another machine names the writer's
      processor. It is no part of the file's check, may be taken out
      with nothing changed, and holds nothing of a person: no name of
      a host or a user, and no path.
  - **What cannot be done is refused as the context is made**, and
    nothing is put in its place: a code this version does not know, or
    a plan from a kernel that promises less than an order and names
    what this machine lacks. An ordered plan can be carried out on any
    machine, since the scalar backend takes every order.
  - **The file carries a check of itself**, of the parts that change
    bits: a small product and the
    bits the machine that wrote it got, worked out again where the
    file is read and compared. A platform whose arithmetic differs in
    a way no plan names is then found as the context is made, and not
    in a result long after.
  - **Other libraries pin by a setting**: MKL holds its routines to one
    set of instructions for a whole process, so that machines having
    that set agree. The file of plans FFTW writes is to save the time
    of planning, and not to make results agree.

## The translator, the tests and other processors

- **The translator says what, and the runtime how.** Its part is idiom
  recognition, as LLVM's recognition of loops that are a copy or a
  fill: a loop or an array statement that is a dot product,
  `Y = Y + A * X`, or a product of matrices, becomes a call of the
  kernel's routine, and the code it writes holds nothing of the
  hardware. That the loop is the pattern, and that what it reads and
  what it writes do not overlap, the translator proves; strict
  arithmetic limits what it may take, elements one by one and never a
  sum reordered. A loop it knows to be short stays a loop, and a routine
  of the kernel takes its scalar backend below a size, so that SPICE's
  products of three by three pay for no call.
- **Tested as now**: under strict arithmetic, each backend against the
  scalar backend's bytes; under fused, each order against a scalar
  definition of itself, byte for byte, in every tile and with every
  choice of a plan that only speed follows; each level against the
  exact referee, its floor held, and the reference compiler's error,
  within a range; the rule of the orders the same from the translator
  and the runtime; and special values and sums that cancel at every
  level.
- **The two libraries of linear algebra are checks kept apart**, on a
  developer's machine: their orders are two of the kernel's codes, so
  their results are the kernel's bit for bit where it is given them.
  Nothing of either is in the repository or its pipeline.
- **Other processors are measured as they are met**: one of ARM, one
  of AMD's and others of Intel's on a pipeline's machines, by what has
  one answer there, and by ratios within one process, never times. The
  bits of a level are held on them already, by a probe that is to
  become a check of this repository's own,
  `docs/design/optimization.md`; left are the stack in a micro-kernel,
  what the topology finds, and speed. A machine that stores its bytes the other way round runs the
  kernel's tests where the runtime's are run: nothing in the kernel
  reads a number by its bytes, and where the platform has no vectors
  for a processor the scalar backend gives the same bits.
