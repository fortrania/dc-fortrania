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
both matrices, and micro-kernels written by a tool from the
kernel's list of shapes, taken above a size fixed for each kind of
vector, [`docs/design/optimization.md`, *A large product is packed and
taken by
micro-kernels*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#a-large-product-is-packed-and-taken-by-micro-kernels).
Left: the topology, plans worked out from it and kept in a file,
threads, buffers each thread keeps, shapes for other processors, and
the routines of BLAS.

| Routines | Bound by | What they take |
|---|---|---|
| `MATMUL`; products of matrices, triangular solves and updates of rank k in the libraries translated | arithmetic: n³ operations over n² values | micro-kernels, packing, blocks for the caches, threads |
| `SUM`, `DOT_PRODUCT`, norms, each element by itself, the first and second levels of BLAS | memory: n operations over n values | routines that call nothing; enough sums under way, under fused arithmetic, for one sum; threads, for more of memory's speed; packing gains nothing |
| `TRANSPOSE`, sections with a step, `PACK`, `RESHAPE` | how memory is read | blocks for the cache, gathers and scatters; no arithmetic |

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
