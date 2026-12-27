# Optimization

How the runtime comes by its speed over many elements at once: it calls
a kernel, a library of its own in [a repository of its
own](https://github.com/dracocephalum/dc-numerics), and what is here is
the runtime's side of that: what of a program reaches the kernel, where
its workspace comes from, and what a program may say of the vectors it
takes. One of the parts of the design, which
[`DESIGN.md`](../../DESIGN.md) lists. The kernel's own design, its
routines, its levels of accuracy and what was measured, is in that
repository: [`docs/design/optimization.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md)
and [`docs/design/fused-arithmetic.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/fused-arithmetic.md).
What is planned here is in
[`docs/planned/optimization.md`](../planned/optimization.md).

## Work over many elements at once is made fast by calling the kernel

The translator writes no fast loop of its own. Where a program works
over many elements at once in a way the language defines no order for,
the translation calls the kernel, the library `Dracocephalum.Numerics`,
and the speed is the kernel's: its vectors, its blocks, its
micro-kernels and its levels of accuracy.

- **Built for `MATMUL`**, below. A loop a program wrote is not given to
  the kernel today; whatever comes of that, its order is the program's
  and is kept.
- **Which patterns of a program are the kernel's to take, and which
  arithmetic takes each**, is in the kernel's repository: [*Many
  elements at once: the
  patterns*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/optimization.md#many-elements-at-once-the-patterns).
  The rule there is that many results at once keep their bits, and the
  terms of one result at once do not.
- **What is built of each pattern here** is the table of
  [`FEATURES.md`, *Optimization*](../../FEATURES.md#optimization).
- **What the kernel does and why**, and what was measured of it, is its
  own design:
  [`docs/design/optimization.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md).

## `MATMUL` of arrays and sections is the kernel's

`Kernel.MultiplyMatrices`, of reals of either precision and of
integers. The lowering of `MATMUL` in
[`language-90.md`](language-90.md) calls it for every product of
numbers, so that each rounds as the process and its level say. The
loops the lowering writes stay for logical and complex arrays.

- **An expression is worked out first, and numbers of another type
  brought to the product's**, into a temporary array, element by
  element in the order they lie: the language brings each number to
  that type before it multiplies, so no bit differs. An array or a
  section of the product's type is taken where it lies. Tested by a
  translated program of fifteen such products, which writes what the
  reference compiler's writes, and has a call of the kernel for each.
- **A section is given by its first element and two distances**, how
  far apart its rows lie and its columns: a step, the dimensions of a
  larger array it does not run through, and rows taken backwards, a
  distance below zero, are all that. The translation writes the call
  without the rows' distances where both are one, and the smallest
  products pay nothing for the rest.
- **Rows that lie apart are brought together.**
  `FortranContext.MultiplyMatrices` has a form with a step between
  the rows of each matrix. Blocks of the rows are brought together in
  the workspace, half a megabyte of a matrix at a time, and the
  routine the plan names is run on each.
  - **The plan is the whole product's**, and no block is planned as a
    product of its own: an order goes by the whole shape, and so the
    bits are those of the same product of copies.
  - **A packed product brings nothing together beside**: packing
    copies a block of each matrix whatever is done, and reads it with
    the step. A long sum, whose blocks are added with their errors, is
    taken a block of its depth at a time, each packed or brought
    together as the product it is.
  - **The smallest products are read where they lie**, those taken an
    element at a time: bringing nine elements together cost more than
    their product.
  - **Every other row, and rows taken backwards, are brought together
    a vector at a time**: steps of 2, -1 and -2, of elements of eight
    and of four bytes whatever they hold. Two vectors that share an
    element are read, and the elements wanted put in order, so that
    the last element read is the last one wanted; rows that fill no
    vector are taken as a vector that ends with the column's last row.
    Any other step is taken an element at a time, four to a turn.
    - **One element at a time took about two cycles each**, where a
      product takes eight elements in less than one; the processor's
      own instruction for elements that lie apart took eight.
    - **The vectors stored are as wide as the product reads**: a
      vector read from what two narrower ones have just stored waits
      for both to reach memory, which cost a product of 16 a side a
      third of its time.
    - **In vectors of 512 bits it is the processor's instruction that
      takes any eight elements of two vectors**: by the platform's
      shuffle of one vector, each vector's elements were checked and
      the halves joined, and a column waited on the one before.
    - **Which way is chosen once for a block**, not for each column.
  - **A block of rows has its part of the product worked out beside
    and copied in**, since a routine stores columns as far apart as it
    has rows; the first matrix that fits one block has none.
  - **A column of the second matrix is brought together whole**,
    however long: a sum is not to be split.
  - **Rows that lie together go the way they went**, and one row, or
    one product in each sum, has no next row to lie apart from.
  - **Tested**: against the bytes of the same product of copies, in
    strict arithmetic and at each level, at a shape for every kind of
    routine, with steps of either sign for each matrix, in blocks
    small enough that a shape is taken in several; with narrower
    vectors and none, single precision and integers; and that a
    context counts the blocks as the kernel's; and a translated
    program of ten such products writes what the reference compiler's
    writes. A step left out of the
    bringing together fails 218 cases; a block of the product copied
    to the first rows, 127; a block of rows read from the wrong rows,
    127; the second matrix's block read as it lay before, 23; and the
    blocks laid over one another in the workspace, 7. The packed
    routines of each width are held so too, with rows and a column
    their tiles leave and sums of several blocks: a step left out of
    one of their six readings fails 7 to 40 cases. Every length of
    column around the vectors' widths is taken with each of those
    steps, in both precisions and integers of both sizes: a wrong
    element in one of the vectors' orders fails 16 to 85 cases, one in
    the turn of four 130, and a step left out of the smallest
    products' reading 37.
  - **What it costs, and what is to follow**:
    [`docs/planned/optimization.md`, *The kernel takes sections whose
    rows lie
    apart*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/optimization.md#the-kernel-takes-sections-whose-rows-lie-apart).
- **Three paths, by size.** A product large enough is packed and taken by
  micro-kernels: [*A large product is packed and taken by
  micro-kernels*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#a-large-product-is-packed-and-taken-by-micro-kernels).
  One of few rows and few products is taken by plain loops: [*A very
  small product is taken by plain
  loops*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#a-very-small-product-is-taken-by-plain-loops).
  What lies between is taken by tiles that read the matrices where they lie, as
  follows, faster while what they read fits the caches.
- **Blocks for the cache, tiles for the registers.** The shared dimension
  is taken 128 at a time, and the rows 512 at a time, so that the part of
  the first matrix being worked on stays in the processor's caches while the
  columns of the product go by. Within a block, a tile of the product two
  vectors tall and four columns wide is kept in registers, eight sums under
  way at once, and the elements of the first matrix are read as they lie.
  Each element of the product still has its products added in order: block
  after block, and within a block one after another.
- **The product starts from zeros**, as the loops' sums start from nothing,
  so an element whose products are none is zero, and the first product is
  added to a zero, as the textbook has it.
- **The blocks' sizes were measured** against 128 by 256, 256 by 64,
  512 by 32 and 128 by 1,024: each was slower on the largest product,
  by up to half, and none clearly faster on the smaller ones.
- **These tiles read the first matrix where it lies.** Copying each
  block into a buffer laid out as their inner loop reads it gave the
  same bits and took a fifth to two fifths longer. A tile of eight sums
  waits on its arithmetic, which copying does not shorten; a tile of 24
  waits on memory, and copying both matrices is what makes it fast, in
  the next section.
- **The product is worked out in the array it is stored to** where the
  statement stores nothing else and storing as it goes changes nothing:
  [`language-90.md`](language-90.md) has when. A temporary array that a
  loop of single elements then copied cost most where the sums are
  short: through the whole pipeline, against the reference compiler's
  program of the same source, a strict product of 1,024 by 1,020 by 32
  went from 1.2 of its time to 0.45 and one of 8 by 8 by 8 from 0.54 to
  0.35, and one of long sums was left where it was.
- **What the kernel took the place of**, on a product of 1,024 by
  1,024: the translation's own loops took 6.2 s, and the reference
  compiler's written in line 1.47 s with the textbook's bits, not
  being blocked for the cache. The kernel gives those bits in about a
  tenth of a second. Every contender as it stands is in [*Where the
  kernel stands beside compilers and
  libraries*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#where-the-kernel-stands-beside-compilers-and-libraries).

## The kernel's workspace is the caller's, and a context takes it from its heap

- **A product is planned before it is worked out**:
  `Kernel.PlanMultiplyMatrices`, of the context's kernel, which was made
  of the context's settings, chooses the routine from the sizes, and
  says how many bytes of workspace that routine wants, a
  `MatrixProductPlan`; `Kernel.MultiplyMatrices` carries the plan out in
  the workspace it is given. It is LAPACK's way, whose routines are
  first asked how much workspace they want. The kernel itself takes no
  memory for a product and rents none: small products want none, their
  few sums being on the stack.
- **Generated code calls the context**, `_context.MultiplyMatrices`,
  which has the kernel plan, brings the workspace, and has it carried
  out. A static routine, with no context, would have nowhere to ask for
  memory but the system.
- **The workspace is one block of the context's heap, kept**: taken when
  a product first wants one, counted as `FortranHeapUsage.KernelWorkspace`,
  replaced by a larger when a larger is wanted, the smaller given back,
  and given back with the rest when the context is disposed. So a host
  that gives a context a heap of its own, or watches what it holds, sees
  this memory as any other; and no block is asked of the system for each
  product, which cost a product of 256 by 256 half its time again when
  it was tried. It is a megabyte or so: a block of each matrix as the
  caches are sized, not as the matrices are.
- **Nothing that grows with the matrices is on the stack.** What a
  routine keeps there is a tile's sums, what a cascade holds, and a few
  rows padded to a vector where the processor reads none under a mask,
  some tens of kilobytes at most whatever the
  product; the workspace is the
  heap's, and a product assigned to an array is worked out in that
  array, [`language-90.md`](language-90.md). A thread's stack is a
  megabyte on some systems, and a host does not always choose it. The
  race of the contenders showed what that spares a program: one
  compiler's code, built for speed, kept the product of two matrices of
  1,024 by 1,020 on the stack before storing it, 8 megabytes, and
  stopped the process on a thread with a stack of one megabyte and of
  four; it has an option that moves such a value to the heap. The
  kernel, and every other contender, ran every shape on a stack of one
  megabyte.
- **Nothing of it is kept from one product to the next but the block.**
  Every routine writes what it reads of its workspace; the tests fill it
  beforehand with what no product holds.
- **Tested**: a small product takes none; a large one's is the bytes its
  plan asks, counted as the kernel's, and serves the next product
  without the heap being asked again; a larger product replaces it by a
  larger, which a smaller one then uses.

## The kernel takes vectors of 512 bits where the processor has them

- **The platform's preference is not the processor's ability.** On
  processors that slow their clock a little under vectors of 512 bits
  the platform prefers 256, and `Vector512.IsHardwareAccelerated` says
  no; `Avx512F.IsSupported` says yes, and code that asks for vectors of
  512 bits is compiled to them all the same: the micro-kernel came out
  as 28 fused operations on registers of 512 bits with no setting made.
- **The kernel asks the processor**, `KernelVectors.HasWide`: the
  reference compiler's library and the libraries of linear algebra take
  512 bits there unasked, and a product of matrices is no scattered use
  of a vector. Through the whole pipeline, the same source translated
  and compiled, a large fused product took 1.7 times the reference
  compiler's time by the platform's preference and 0.7 by the
  processor's.
- **A host may say the most bits a vector is to have**: the
  application's setting `Fortrania.KernelMaxVectorBitWidth`, and else
  the environment variable `FORTRANIA_KernelMaxVectorBitWidth`, read
  once. Unset or empty is every width the processor has, and is kept
  as the largest number there is, so that whoever asks compares one
  number and never asks whether one was given. Zero is a number as any
  other: no bits, and so no vector.
  - **512 or more**: vectors of 512 bits where the processor has them.
  - **256 up to 512**: vectors of 256 bits where it has those.
  - **128 up to 256**: vectors of 128 bits, which every processor of
    the x64 and Arm64 architectures has, so that the micro-kernels a
    processor of Arm takes can be tried on any machine.
  - **Less than 128, zero among them**: no vector at all, the scalar
    backend, one element at a time: every arithmetic's definition, for
    finding where a result comes from, without turning off the
    platform's own use of the processor for the whole process.
  - **What is no whole number of bits** is refused where it was said.

  It changes speed and never a bit. The libraries it is set beside can
  be held to narrower vectors only for a whole process, by a variable
  read as they start.
- **A host may say the level of the kernel's arithmetic the same way**:
  the application's setting `Fortrania.KernelArithmeticAccuracy`, and
  else the environment variable `FORTRANIA_KernelArithmeticAccuracy`,
  read once. A level is given by its name, in any case. Unset or empty
  is the kernel's own choice, and what names no level is refused as the
  first context is made.
- **A context says the same for itself, and the level of the
  kernel's arithmetic**: `FortranContextOptions.Kernel` has
  `MaxVectorBitWidth` and `ArithmeticAccuracy`, each left unset
  for what the process says above, and where the process says nothing
  for the kernel's own choice.
  - **Settled as the context is made, and the same for its life**:
    `KernelOptions`, which the planner takes with a routine's
    sizes, so that no routine of the kernel asks the process anything.
    Whoever wants another makes another context. A level that is none
    there is, or fewer bits than none, is refused there.
  - **The kernel reads no setting and no environment variable.** What
    is said outside the program is read on the runtime's side,
    `FortranContextOptionsExtensions`, which makes the kernel's settings
    of a context's options and the process's; the kernel's files
    name nothing of the runtime. It is the line the kernel was taken
    out along, into a library of its own, which knows nothing of
    Fortran. The runtime references it and names five of its types:
    `Kernel`, `KernelOptions`, `ArithmeticAccuracy`, a plan and
    `SpecialFunctions`. It has a repository and a package of its own,
    and the runtime's package names that one as what it depends on.
  - **The kernel is entered by one class, `Kernel`**, made of its
    `KernelOptions`: the level of its arithmetic, and the most bits a
    vector may have. It gives plans, and what plans give;
    a level that is none there is, or fewer bits than none, it refuses
    as it is made. A context holds one. Beside it the runtime's own
    files name the options, the level, a plan and the special
    functions, and nothing else of the kernel, whose types no longer
    bear the language's name.
  - **The level is a context's to say, and nothing of it is the
    process's alone**: no code the translator writes holds a choice
    of arithmetic, so two contexts of one process may take two levels.
    The level also chooses, in the runtime, between the two routines of
    `ERF` and `ERFC` in single precision:
    [`language-90.md`](language-90.md).
  - **Tested**: what the options give and leave to the process; that
    each level plans its order, a cap below any vector the scalar
    backend, and a cap of 128, 256 or 511 bits no wider vector; that a
    context capped at none, 128, 256 and 512 bits gives the same bytes,
    and one that takes no vectors no workspace.
- **What the wider vectors gain**, no setting made, against those the
  platform prefers: 0.42 to 0.58 of the time for every arithmetic at
  64 by 56 by 64 and at 256 by 252 by 256.
- **The micro-kernels are written for each width by name**, 128, 256
  and 512 bits, by the generator, from one text in which only the
  number in the vectors' names differs; `MicroKernelShape` lists the
  tile of each. Written in the vectors whose width the platform
  chooses, as they first were, a width could not be asked for, nor the
  128 bits of Arm tried on a machine of 256. The loops of a very small
  product and of the eight lanes are built for each width too. Those of
  the strict tiles, of `Highest` and of the pass that adds a block with
  its errors are in vectors of 512 bits and then in those whose width
  the platform chooses, and are to follow.
  - **At 256 bits the tile stays 3 vectors of rows by 4 columns.** On a
    processor of 256 bits a routine has 16 registers, and 12 sums, the
    3 vectors read of the first matrix and one value of the second fill
    them. Tried against it with the platform held to such a processor's
    instructions, a fused product of 256 by 252 by 256: 2 by 6 took
    1.05 times as long, 4 by 3 from 1.04 to 1.18, and 1 by 12 from 1.15
    to 1.22. The tile of 512 bits, 2 by 14, has 32 registers to fill.
  - **At 128 bits the tile is the same, and is not measured**: a
    processor of Arm64 has 32 registers and may want a larger one,
    which is for a machine of that kind to say.
- **Tested**: how the setting and the variable are read and what is
  refused; that with nothing set the kernel follows the processor.
  Every routine's bytes are held to the scalar backend's in
  micro-kernels of each of the three widths, whatever the machine.
