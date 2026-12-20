# Optimization

What of the runtime is written for speed over many elements at once: its
kernel, and of it what is built. One of the parts of the design, which
[`DESIGN.md`](../../DESIGN.md) lists. The rest is planned in
[`docs/planned/optimization.md`](../planned/optimization.md), with what
compilers were measured to do, and the kernel's plan in
[`docs/planned/language-90.md`, *Speed, afterwards: the
kernel*](../planned/language-90.md#speed-afterwards-the-kernel).

## The kernel's routines give the textbook's bits by default, as fast as that allows

The kernel is `FortranKernel`, internal to the runtime: the routines that
work over many elements at once, behind `Fortran`, the runtime's core,
which is what generated code calls. Not a kernel of SPICE's, which is a
file of data. Its routines take strict arithmetic unless the process
chooses fused, below: every operation rounded where the program writes
it, and every sum taken from nothing in the definition's order. So under
it they work on many results at once and never on the terms of one
result at once; a product and a sum are two instructions, never one.

- **Each routine has a body for each backend, and takes its arithmetic
  as a type.** The backends are nested classes: `FortranKernel.Simd`, with
  the platform's vectors, and `FortranKernel.Scalar`, one element at a
  time, which says what a result is and which a processor without vectors
  runs. A routine of `FortranKernel` itself dispatches: it chooses the
  arithmetic and the backend and calls that backend's routine; each
  family of routines has a file of its own, `FortranKernel.Matrices.cs` for
  `MATMUL`, with the sizes it is tuned by.
- **The arithmetic is a structure the routine is given as a type
  argument**, one of `IFortranArithmetic<T>`, which holds the operations
  whose rounding it decides, a product added to a sum among them, of one
  value and of vectors of each width. `StrictArithmetic<T>` is the one
  built. The platform's compiler builds a routine once for each structure
  and writes its operations in line, so the arithmetic costs nothing: the
  machine code of `MATMUL`'s tiles under strict arithmetic has the same
  instructions as when they were written with the operators, twelve
  products and twelve sums of vectors, and no call to the structure.
  Fused arithmetic, which changes bits, is another structure, and the
  same loops: [*Fused arithmetic rounds a product and its sum once, and
  takes a long sum in
  parts*](#fused-arithmetic-rounds-a-product-and-its-sum-once-and-takes-a-long-sum-in-parts).
- **The tests hold `Simd` to `Scalar`, under each arithmetic built, byte
  for byte**: at every size around the width of the processor's vectors and
  around the kernel's blocks, with columns further apart than their rows
  need, with values over sixty powers of two, and with values that are no
  number, infinite, or zeros of either sign. They call `Simd` whether or
  not the platform has vectors, which it then works one element at a
  time, so its loops are held to `Scalar` on any machine. Taking the order
  of one block's additions back to front fails them, which is what they
  are for.
- **The vectors are the platform's own**, which the platform's compiler
  turns into the processor's instructions: `Vector512<T>` first, where the
  platform uses vectors of 512 bits, then `Vector<T>`, of the width it
  chooses, for the rows those leave, then single elements. A narrower or a
  wider vector changes the speed and not a bit.
- **Where 512 bits are used is the platform's to say, and the host's to
  ask.** The platform uses them on the processors that keep their clock
  with them. Where a processor slows its clock for them, as Intel's of the
  Cascade Lake generation do, it does not unless the host sets
  `DOTNET_PreferredVectorBitWidth=512` for its process: the process's
  choice, since the slower clock is every thread's. The runtime sets
  nothing. The tests pass at either width, and take the routines of 512
  bits only on a machine that uses them, which a fault put into those
  routines on purpose showed.
- **No vectors at all is the platform's to ask too**:
  `DOTNET_EnableHWIntrinsic=0` has the dispatch take `Scalar`, which gives
  the same bits, and is how a result is diagnosed: a difference that
  stays is not the kernel's. The kernel's tests pass so too.
- **Each routine is compiled for speed at its first call**, with
  `MethodImplOptions.AggressiveOptimization`: a routine called once on a
  large product would otherwise run its long loops in code compiled for
  starting quickly.

## `MATMUL` of arrays whose rows lie together is the kernel's

`FortranKernel.MultiplyMatrices`, of reals of either precision and of
integers. The lowering of `MATMUL` in
[`language-90.md`](language-90.md) calls it where it can take the two: the
same type for both and for what they give; each an array, a section, or an
array worked out before, and not an expression; and each with the rows of a
column one after another, which a vector given first need not have. Every
other form is the loops the lowering writes, which give the same bits.

- **Two paths, by size.** A product large enough is packed and taken by
  micro-kernels: [*A large product is packed and taken by
  micro-kernels*](#a-large-product-is-packed-and-taken-by-micro-kernels).
  A smaller one is taken by tiles that read the matrices where they lie,
  as follows, faster while what they read fits the caches.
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
- **The sizes of these tiles were measured**, with blocks of 64 products
  then, on a machine of the x64 architecture whose
  vectors take four doubles, against the other shapes tried, 128 by 256,
  256 by 64, 512 by 32 and 128 by 1,024: each was slower on the largest
  product, by up to half, and none clearly faster on the smaller ones,
  where runs of one shape differed from each other by a fifth.
- **These tiles read the first matrix where it lies.** Copying each block
  into a buffer laid out as their inner loop reads it, with tiles of two,
  three and four vectors, gave the same bits and was slower on that
  machine, every shape tried: by five rounds taken in turn on the largest
  product, 523 ms against the best of the copies' 638 ms; with vectors of
  512 bits, 226 ms against 323 ms. A tile of eight sums waits on its
  arithmetic, which copying does not shorten; a tile of 24 waits on
  memory, and copying both matrices is what makes it fast, in the next
  section.
- **The product is worked out in the array it is stored to** where the
  statement stores nothing else and storing as it goes changes nothing:
  [`language-90.md`](language-90.md) has when. Before, every product
  went into a temporary array that a loop of single elements then
  copied, and a temporary array too large for the arena's shared block
  was taken from the heap at each call. One source, `C = MATMUL ( A, B )`
  in double precision, translated and compiled, against the reference
  compiler's program of the same source, each pair of runs taken in
  turn in one process, with vectors of 512 bits; the kernel's time over
  the reference compiler's:

  | Rows by shared by columns | Strict, before | Strict | `Normal`, before | `Normal` |
  |---|---|---|---|---|
  | 8 by 8 by 8 | 0.54 | 0.35 | 0.57 | 0.41 |
  | 64 by 56 by 64 | 0.72 | 0.54 | 0.50 | 0.40 |
  | 256 by 252 by 256 | 1.00 | 0.92 | 0.68 | 0.61 |
  | 1,024 by 1,020 by 32 | 1.22 | 0.45 | 1.58 | 0.37 |
  | 1,024 by 1,020 by 1,024 | 1.01 | 1.00 | 0.67 | 0.58 |
  | 512 by 510 by 8,192 | 0.99 | 0.99 | 0.70 | 0.69 |

  The copy cost most where the sums are short, a product of 32 along
  the shared dimension coming to a quarter of its time, and nothing
  where they are long. In the same race BLIS took 0.75, 0.55, 0.28,
  0.53 and 0.58 from the third row down, and MKL 0.30, 0.52, 0.20, 0.50
  and 0.53: `Normal` is within a tenth of BLIS on the large square
  products and ahead of it on the small one, a third behind on the
  shallow one, and a fifth behind on the deepest, where it compensates
  the adding of 32 blocks and BLIS does not. At 3 by 3 by 3 the call
  still takes twice the reference compiler's time, which writes so
  small a product in line.

Measured on that machine, an Intel processor of the Cascade Lake
generation, a product of two matrices of 1,024 by 1,024 in double
precision. The machine's load changed from one session to the next, so the
programs were run in turn, five rounds in one session, and the table has
the mean of each:

| Worked out by | Bits | Time |
|---|---|---|
| The reference compiler's library, at any level of optimization | its own order | 0.21 s |
| The kernel, with vectors of 512 bits | the textbook's | 0.26 s |
| The kernel | the textbook's | 0.44 s |
| The reference compiler's loops, in line, `-Ofast -march=native` with vectors of 512 bits | its own order, a product and a sum in one rounding | 0.85 s |
| The reference compiler's loops, in line at `-O2` | the textbook's | 1.47 s |

The translation's loops before the kernel took 6.2 s, in an earlier
session. The library is free to take its sums in another order, which its
results show it does, and strict arithmetic is not; the reference
compiler's loops written in line, with every option that makes them
faster, are not blocked for the cache, and wait on memory. The reference
compiler's times are of its `CPU_TIME`, which on Windows moves in steps of
15.6 ms. Small products cost the kernel
no more than loops: at two by two and three by three a call took about as
long as the loops it stands for, and at eight by eight a tenth of their
time.

## A large product is packed and taken by micro-kernels

`FortranKernel.Simd.MultiplyPacked`, taken where a product is large enough
to pay for packing: from 192 by 192 by 192 products in vectors of 512
bits, and from 352 by 352 by 352 in `Vector<T>`. Its loops are BLIS's,
around micro-kernels the runtime's generator writes:
[`docs/planned/optimization.md`, *The
planner*](../planned/optimization.md#the-planner).

- **The loops.** The product's columns 4,096 at a time, the shared
  dimension 128 at a time and the rows 512 at a time. Each block of the
  second matrix is copied, once for each block of the shared dimension,
  into panels as wide as a tile, each step its columns' values one after
  another; each block of the first into panels as tall as a tile, each
  step its rows one after another; and the micro-kernel is then run over
  each tile of the product. The buffers are taken for each call and given
  back; a buffer for each thread comes with threads.
- **A micro-kernel calls nothing.** The platform's compiler gives a
  routine that calls nothing every register the processor has; in one
  that makes a call, values kept through a loop stay in the registers a
  call preserves, ten on Windows, and the rest go to the stack. Each
  micro-kernel keeps every sum in a variable of its own and calls
  nothing: in its machine code the 4 by 6 tile of 512 bits takes its 24
  fused operations in registers up to the 32nd, and the 3 by 4 tile of
  256 bits its 12, and neither loop touches the stack.
- **Their shapes are the runtime's list, `MicroKernelShape.Tiles`**: 4
  vectors of rows by 6 columns in vectors of 512 bits, 24 sums, which came
  nearest the processor's peak; 3 by 4 in `Vector<T>`, 12 sums, as fast as
  larger tiles in vectors of 256 bits and within the 16 registers of a
  processor that has no more. Each tile has three more: one vector by as
  many columns, for the rows the tiles leave; as many vectors by one
  column, for the columns; and one by one, for what both leave. Rows past
  the last whole vector are taken one element at a time.
- **They are written by a tool, not by hand**: `tools/microkernels`
  writes them from the list into `FortranKernel.MicroKernels.g.cs`, with
  the routines that choose among them by the kind of vector, and its
  tests hold the file in the tree to what it writes. A tile of 24 sums is
  some 90 lines that differ only in their numbers.
- **Strict arithmetic keeps its bits**: packing moves values, the blocks
  and tiles divide the product by its elements, and a micro-kernel adds
  each block's products to an element's sum so far, in order. Under fused
  arithmetic each block of 128 products is a part, summed from nothing
  and then added.
- **Tested as the rest of the kernel**: on each path, the tiles and the
  packed micro-kernels of either kind of vector whatever the platform
  has, at every shape the tests take and around the blocks and tiles,
  under both arithmetics and for every type, against the scalar backend's
  bytes, with vectors of 512 bits, of the platform's width and none. A
  fault put into a tile on purpose failed 28 of them.
- **Where packing starts was measured** in one process, the tiles and
  the packed micro-kernels taken in turn at each size: in vectors of 512
  bits the packed came even at about 192 by 192 by 192 and took half the
  time from 512; in vectors of 256 bits it came even at about 320 and
  took half the time at 768. Below, it costs up to five times as much, as
  what the tiles read fits the caches and copying it gains nothing.

Measured as before, a product of 1,024 by 1,024 in double precision, the
programs run in turn, six rounds in one session, each the best of five
products after three; the median and the fastest of the six:

| Worked out by | Vectors | Median | Fastest |
|---|---|---|---|
| The kernel, fused, packed | 512 bits | 73 ms | 52 ms |
| The kernel, strict, packed | 512 bits | 128 ms | 80 ms |
| The kernel, fused, packed | 256 bits | 138 ms | 108 ms |
| The kernel before packing, strict | 512 bits | 172 ms | 159 ms |
| The reference compiler's library | its own choice | 190 ms | 150 ms |
| The kernel before packing, fused | 512 bits | 197 ms | 129 ms |
| The kernel before packing, fused | 256 bits | 251 ms | 171 ms |
| The kernel, strict, packed | 256 bits | 276 ms | 150 ms |
| The kernel before packing, strict | 256 bits | 362 ms | 282 ms |

The reference compiler's library was slower in that session than in
others, where its median came to 105 and 144 ms; in each of those, timed
against the same structure built for the experiment, the fused packed
kernel of 512 bits was the faster, 84 ms against 105 and 117 against 144.
Strict, packed, gives the textbook's bits about eleven times as fast as
the reference compiler's loops in line at `-O2`, 1.47 s in the table
above, which give the same bits.

## Fused arithmetic rounds a product and its sum once, and takes a long sum in parts

`FusedArithmetic<T>`, which a process chooses, as
[`docs/planned/optimization.md`, *Choosing the arithmetic, and what runs
it*](../planned/optimization.md#choosing-the-arithmetic-and-what-runs-it)
has it. Built for `MATMUL` of reals of either precision; integers, whose
products are exact, keep to strict arithmetic whatever is chosen.

- **A product and its sum are one operation**, rounded once: the
  platform's `FusedMultiplyAdd`, of one value and of vectors of each
  width, one instruction where the processor has it. Where it has none
  the platform rounds once all the same, in software and slower; the
  kernel's tests pass with no vectors at all, where it does so, and give
  the same bytes as with them.
- **A long sum was first taken in parts of one length**, and is now
  taken in the order its level names, [*A fused product takes each sum
  in the order its level
  names*](#a-fused-product-takes-each-sum-in-the-order-its-level-names).
  That first order is gone from the code; it is kept here for what it
  showed, and the measurements below were made with it. Each block of
  the shared dimension, 128 products, was summed from nothing, and each
  part's sum then added to the sum of the parts before it. Fusing alone came no nearer the exact
  result: a dot product's error is the rounding of its running sum, once
  a step in either arithmetic, and the rounding of each product it saves
  is small beside it. Measured, fused without parts was within one part
  in a hundred of strict, sometimes nearer and sometimes not; with parts,
  the error of a sum grows with the length of a part and the number of
  parts, and not with the whole length. The parts are the blocks the
  SIMD backend takes the shared dimension in for the cache,
  `FortranKernel.BlockDepth`, and the scalar backend takes the same, so
  as built they never follow the width of a vector: the same bits on
  every machine and every backend, which the tests hold. That is what is
  built and not a promise: fused arithmetic promises nearness and no
  bits, and its plan may follow the machine, [`docs/planned/optimization.md`,
  *Choosing the arithmetic, and what runs
  it*](../planned/optimization.md#choosing-the-arithmetic-and-what-runs-it).
- **The switch is read once, as the routine is entered**:
  `FortranArithmetic.IsFused`, from the application's setting
  `Fortrania.EnableFusedArithmetic` and else the environment variable
  `FORTRANIA_EnableFusedArithmetic`, declared a feature switch of the
  platform's. The routine then calls the backend's routine built for the
  arithmetic, whose loops never see the switch.
- **What is set against the reference compiler says strict**, so that
  fused arithmetic becoming the default changes none of it: the runtime's
  tests and the translator's, by their projects' settings, a test holding
  that the setting wins over the environment; and the programs the
  conformance tool translates, by the project it writes for each.
- **Tested**: under fused arithmetic as under strict, the SIMD backend
  gives the scalar backend's bytes, at every shape the kernel's tests
  take and over values of every kind, with vectors of either width and
  with none; a product and a sum whose two roundings give zero give the
  one rounding's -2^-60; and against an exact referee, which works the
  sums of products out in whole numbers of any size, fused arithmetic's
  mean error and largest over the tests are no larger than strict's, and
  over sums of a thousand products less than half of them. Taking the
  parts away fails the last.

How near, measured when the parts were of 64 products, before the blocks
were of 128; with parts of 128 the same tests pass. In the error of
every element of products of 20 to 200 rows
and 20 to 100 columns, against the sum of its products' sizes; values
from 0 to 1, from -0.5 to 0.5, and over sixty powers of two:

| Values, products summed | Strict: mean, largest | Fused: mean, largest |
|---|---|---|
| from 0 to 1, 1,000 | 6.5e-16, 3.4e-15 | 9.4e-17, 3.7e-16 |
| either sign, 1,000 | 3.2e-17, 2.3e-16 | 9.6e-18, 4.8e-17 |
| over sixty powers of two, 1,000 | 2.9e-16, 1.8e-15 | 1.0e-16, 5.6e-16 |
| either sign, 5,000 | 3.3e-17, 1.8e-16 | 6.2e-18, 3.9e-17 |
| either sign, 200 | 3.1e-17, 2.5e-16 | 2.0e-17, 1.2e-16 |
| either sign, 64 | 3.3e-17, 3.1e-16 | 3.1e-17, 3.3e-16 |
| either sign, 10 | 3.8e-17, 3.1e-16 | 3.3e-17, 3.1e-16 |

A sum of one part is fusing alone: its mean came no further, and its
largest at times a little further, by up to a sixteenth at 64 products;
over the tests, as the rule asks, neither is further.

How fast, on the machine of the table above, a product of 1,024 by 1,024
in double precision, the programs run in turn, five rounds in one
session, each the best of five products after three:

| Worked out by | Time |
|---|---|
| The reference compiler's library | 123 ms, from 67 to 160 |
| The kernel, fused, with vectors of 512 bits | 155 ms |
| The kernel, strict, with vectors of 512 bits | 237 ms |
| The kernel, fused | 294 ms |
| The kernel, strict | 488 ms |

The reference compiler's library is timed here by its own clock of the
finest steps, after products to warm it, as the kernel is; in the table
above it is one product, from cold. Fused arithmetic gives one bit
pattern at either width, which a sum of the product's bytes showed.

- **What nearness does not settle.** A value that is not a number, and
  an infinity met as an operand, come out as under strict arithmetic. A
  product too large for the type, whose sum is not, overflows under
  strict arithmetic and not under fused, which never rounds the product
  alone; a product too small is kept where strict rounds it; and a sum
  taken in parts may overflow, or not, at another step than the running
  sum would. Fused arithmetic is chosen, and these are its own.

## Fused arithmetic has a level, and the order of a sum is a value

The first of what [`docs/planned/optimization.md`, *How near fused
arithmetic comes: a level, and an order for each
sum*](../planned/optimization.md#how-near-fused-arithmetic-comes-a-level-and-an-order-for-each-sum)
plans. Built: the setting and the order's value, which the product of
matrices takes, [*A fused product takes each sum in the order its level
names*](#a-fused-product-takes-each-sum-in-the-order-its-level-names).

- **The level is `FortranArithmetic.Accuracy`**, read once beside the
  switch and from the same two places: the application's setting
  `Fortrania.FusedArithmeticAccuracy`, and where that is unset or empty
  the environment variable `FORTRANIA_FusedArithmeticAccuracy`. `Normal`,
  `High`, `Higher`, which is the default, or `Highest`, in any case.
- **A level is named, and a name that is none stops the first routine
  that asks**, saying which of the two held it. A misspelt level taken
  for the default would give other bits than were asked for and say
  nothing. A number is refused too, though the levels have numbers, -2
  to 1, to keep their order: a number in a setting would promise that
  they never change. Each name is compared whole, since the platform's
  own reading of an enumeration takes numbers and lists of names.
- **The order is `SummationOrder`**, five numbers: the kind, of parts,
  tiers, a cascade or compensated; the length of a part; of a group; the
  depth of a block; and from how many blocks their adding is
  compensated. It is written as the plan's code and read back from it,
  `T16-64.k256.c8`, and a text that is no code is refused whole: a
  length with a sign or a space, tiers whose group is not a whole
  number of parts, a suffix twice or out of its place.
- **`SummationOrder.Choose` gives a level's order for a length**, the
  plan's draft: `P128.k256.c8` for `Normal`; for `High`, `P8.k256.c8` up
  to 64 products and `T16-64.k256.c8` above; `C8.k256.c8` for `Higher`;
  `D2` for `Highest`. It takes the level and the length and nothing of
  the machine, which is what lets a level give the same bits everywhere.
- **Tested**: every kind's code written and read back to the same
  value; two dozen texts that are no code; each level's order at short
  and long sums; the setting before the variable, an empty one as
  unset, and what names no level refused with where it was said.

## A fused product takes each sum in the order its level names

`MATMUL` of reals under fused arithmetic. The order is
`SummationOrder.Choose` of the process's level and the sum's length, as
the section above has it; `Highest`'s is [*`Highest` keeps every
rounding error of a sum*](#highest-keeps-every-rounding-error-of-a-sum).
The blocks' additions are compensated as the
levels ask, [*The adding of blocks is compensated in a long
sum*](#the-adding-of-blocks-is-compensated-in-a-long-sum).

- **The scalar backend is each order's definition**: an element's
  products block after block, the first block's sum kept and each later
  one's added; within a block, parts each summed from nothing, added one
  after another, in groups for tiers, or folded as a counter in binary
  carries for a cascade. The SIMD backend is held to its bytes.
- **Two micro-kernels serve every order**, one for parts and tiers and
  one for a cascade: the lengths of a part and of a group are arguments,
  bounds of loops. `tools/microkernels` writes them, for each tile, into
  `FortranKernel.OrderedMicroKernels.g.cs`. A block's last part goes from
  the registers to the product, and a group's to the block's sum, never
  by way of memory.
- **A large product is packed and taken by a tile of 2 vectors of rows
  by 14 columns** in vectors of 512 bits, 3 by 4 in narrower ones, in
  blocks of 256 rows and of the order's depth, 256 for every level. The
  first block's sums are stored and the product is never cleared.
- **A tile the product's edge cuts is taken whole, apart.** The panels
  are packed with zeros past the edge, the micro-kernel that takes every
  other tile fills a tile of its own, and what the product has of it is
  copied in before and out after. So an element at an edge has the order
  of any other, and there is one micro-kernel for a kind of vector where
  strict arithmetic's packing has four.
- **A small product is read where it lies**, below 128 by 128 by 128
  products: a tile of 2 vectors of rows by 4 columns, each column of the
  second matrix by an address of its own, and the three shapes that take
  what it leaves. Rows that fill no vector are padded with zeros to one,
  on the stack, and taken as an edge is.
- **The packed areas are one workspace, the caller's to bring**, [*The
  kernel's workspace is the caller's, and a context takes it from its
  heap*](#the-kernels-workspace-is-the-callers-and-a-context-takes-it-from-its-heap).
  Taken anew for each call, memory of half a megabyte and more was asked
  of the system every time, which made a product of 256 by 256 half as
  slow again.
- **Tested**: each path, packed and in place, of either kind of vector,
  and the entry that chooses, against the scalar backend's bytes: for
  the orders the levels take and for ragged ones, at sizes around the
  tiles, parts, groups and blocks, in both precisions, with values that
  are no number, infinite, or zeros of either sign; the tiers' cases
  fail where the definition forgets its groups. And each level against
  the exact referee: no further than strict arithmetic over the tests,
  `High` within four fifths of `Normal`'s error at a thousand products,
  `Higher` as near as `High`.

How fast, against the fused product as it was, parts of 128 in blocks of
128 by tiles of 4 by 6, in one process and in turn, as a ratio of time,
less being faster; vectors of 512 bits:

| Rows, columns, products summed | `Normal` | `High` | `Higher` |
|---|---|---|---|
| 1,024 by 1,020, 1,024 | 1.05 | 1.15 | 1.35 |
| 256 by 252, 256 | 1.04 | 1.11 | 1.31 |
| 128 by 126, 128 | 1.12 | 1.11 | 1.35 |
| 64 by 56, 64 | 1.2 | 1.2 | 1.5 |
| 20 by 20, 20 | 2.0 | 1.8 | 2.5 |
| 8 by 8, 8 | 2.3 | 2.5 | 2.1 |

- **What it was is `Normal`'s order but for the depth of a block**, so
  `Normal` is the like for like: level with it from 128 rows up, where a
  ratio so measured holds to about a twentieth.
- **A very small product paid for the orders' machinery**, a tenth to
  three tenths of a microsecond a call, the whole of its time doubled,
  as the last two rows show; mended since, [*A very small product is
  taken by plain loops*](#a-very-small-product-is-taken-by-plain-loops).
- **The speed the plan measured is not here yet**: its faster packing
  of the second matrix is still to be built, and the sizes are those of
  one processor.

## The kernel's workspace is the caller's, and a context takes it from its heap

- **A product is planned before it is worked out**:
  `FortranKernel.PlanMultiplyMatrices` reads the process's arithmetic and
  level, chooses the routine from the sizes, and says how many bytes of
  workspace that routine wants, a `MatrixProductPlan`;
  `FortranKernel.MultiplyMatrices` carries the plan out in the workspace
  it is given. It is LAPACK's way, whose routines are first asked how
  much workspace they want. The kernel itself takes no memory for a
  product and rents none: small products want none, their few sums being
  on the stack.
- **Generated code calls the context**, `_context.MultiplyMatrices`,
  which has the kernel plan, brings the workspace, and has it carried
  out. The static routine generated code called before is gone: with no
  context, it had nowhere to ask for memory but the system.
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
  routine keeps there is a tile's sums, what a cascade holds and a few
  rows padded to a vector, some tens of kilobytes at most whatever the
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

## A very small product is taken by plain loops

A fused product of up to 24 by 24 by 24 products, where its order
allows; and a strict one of few rows, further down.

- **A short sum's order is its parts added one after another**: one
  block; within it one group of tiers; or a cascade of three parts at
  most, which a cascade folds in that very order. `IsPartsInTurn` says
  so of an order and a length: up to 256 products at `Normal`, 64 at
  `High`, 24 at `Higher`.
- **Such a product needs no tile, no scratch and no padding**, which
  were most of its time: `MultiplyOrderedSmall` is loops, a vector of
  rows at a time and then single rows, each sum a part at a time. It
  gives the order's bits, held to the scalar backend's as every other
  path is.
- **Four columns are taken at once.** One sum under way waits out each
  operation before the next begins, and a product of 16 by 16 by 16
  took four times as long that way as with four.
- **Tested**: against the scalar backend's bytes wherever the order
  allows it, and by the entry that chooses; where an order is its parts
  one after another and where not, at each edge. A cascade of four
  parts let through fails five cases.

Against the fused product as it was, as a ratio of time; vectors as the
platform chooses them, of 256 bits, and of 512:

| Rows, columns, products summed | `Normal`, 256 | `Higher`, 256 | `Normal`, 512 | `Higher`, 512 |
|---|---|---|---|---|
| 3 by 3, 3 | 1.3 | 1.3 | 0.9 | 0.9 |
| 4 by 4, 4 | 1.3 | 1.2 | 0.8 | 0.7 |
| 8 by 8, 8 | 1.1 | 1.0 | 1.1 | 1.1 |
| 16 by 16, 16 | 1.05 | 1.1 | 1.8 | 1.9 |
| 20 by 20, 20 | 1.1 | 1.2 | 1.5 | 1.7 |
| 24 by 20, 20 | 1.1 | 1.25 | 1.9 | 2.0 |

A ratio at these sizes holds to a fifth or so: a product of 3 by 3 is a
tenth of a microsecond. With vectors of 512 bits the rows were still
taken 256 bits at a time here, where what was there took them 512 at a
time; that is what the following mends.

- **The loops are written once and built for each width**, 128, 256 and
  512 bits: `IKernelVector` is the vectors of one width as a loop uses
  them, a type argument as the arithmetic is, so that the platform's
  compiler writes its operations in line. The platform's vectors of
  each width have the same operations and share no interface a program
  may use.
- **The rows that fill no vector are read and stored under a mask**, as
  a vector all the same, the processor touching nothing past them:
  where it has such instructions, as every one of the x64 architecture
  with vectors of 256 bits does, for reals and for integers of 32 and of
  64 bits. Elsewhere they are taken one element at a time, as before. A
  row's sum is its own, so no bit changes. OpenBLAS's routines for small
  matrices do the same, and were what showed it.
- **The vectors are the narrowest that hold every row**, of those the
  plan allows: four rows fill a vector of four, which one of eight
  would take under a mask, a little slower.
- **Columns that make no four are taken as four**, the first standing in
  for those not there, whose sums are worked out and not stored. It
  costs no time, since the sums wait on one another and not on the
  processor, and one loop serves where there were two.
- **A product of few elements takes every order of one block by such
  loops**, sixteen elements at most: tiers of several groups and a
  cascade of many parts, each part summed as above and then added to its
  group, or folded into the sums held as a counter in binary carries, as
  the scalar backend has it. The small tiles spent most of such a
  product's time setting up: `Higher`'s cascade took four to six times
  `Normal`'s time on one element of 32 products or more, about a
  microsecond, and takes 1.3 to 1.9 times now; 3 by 3 elements of 64
  products went from 6 times to 2. From 8 by 8 elements the tiles stay
  the faster for those orders, 1.7 times, and keep them.
- **Strict arithmetic takes the same loops**, where the product has few
  rows, two vectors' worth at most, and few products, up to 16 by 16 by
  16: one sum from end to end is the textbook's order. Against the
  strict tiles, in vectors of 512 bits: two fifths of their time at 3
  by 3 by 3 and at 6 by 6 by 6, 0.85 at 8 by 8 by 8, about theirs at 12
  and at 16, and a quarter at 3 by 24 by 24; more than theirs from 24
  by 24 by 24, and at 100 rows by 4 by 4, which stay the tiles'.
- **What a call does before its loops was cut**: whether an order keeps
  errors over a length was asked by dividing, the tile by going through
  a list, and each of several small routines by a call. A product of 3
  by 3 takes about as long as a few of those.
- **Tested**: every count of rows from one to two vectors and a row, at
  each width, with the first matrix ending where its storage ends and
  the product between two values that are to stay; and the bytes of
  every shape of the other tests, strict and fused, at each width.

Through the whole pipeline, one source translated and compiled, against
the reference compiler's program of the same source, which writes a
product so small in line; the time over the reference compiler's, in
vectors of 512 bits, with OpenBLAS called with the same matrices
beside:

| Rows by columns by products summed | Strict, before | Strict | `Normal`, before | `Normal` | OpenBLAS |
|---|---|---|---|---|---|
| 3 by 3 by 3 | 2.0 | 1.0 | 2.3 | 1.0 to 1.1 | 0.9 to 1.0 |
| 4 by 4 by 4 | | 0.7 | | 0.8 | 0.65 to 0.8 |
| 6 by 6 by 6 | | 0.44 | | 0.43 to 0.46 | 0.3 |
| 8 by 8 by 8 | 0.30 to 0.35 | 0.27 | 0.41 to 0.47 | 0.26 | 0.23 to 0.27 |
| 16 by 16 by 16 | | 0.16 | | 0.15 to 0.16 | 0.085 |
| 24 by 24 by 24 | | 0.16 | | 0.12 to 0.16 | 0.06 to 0.07 |

At 16 and at 24 OpenBLAS takes half the kernel's time: its tiles there
are of up to four vectors of rows by four or six columns. Two vectors of
rows at a time in these loops gained a sixth at 20 and at 24 and lost
as much from 5 to 12, in one routine or in two, and was left out; it is
booked with the measurements still to make.

## The adding of blocks is compensated in a long sum

Every level but `Highest` asks it from eight blocks on, 2,048 products:
`.c8` in its order's code.

- **Each addition of a block to the product keeps its own rounding
  error**, Knuth's TwoSum, in a matrix beside the product, and the
  errors are added at the end. So the error of a long sum no longer
  grows with its blocks: at 4,096 products, values from 0 to 1, a mean
  error of half to six tenths of what the same order leaves without.
- **A sum that is an infinity or not a number is given as it is**, and
  its errors are left out: the error of an addition that overflows is
  not a number, and would make a not-a-number of an infinity.
- **It is done around the routines, and not in the micro-kernels**:
  each block's sums are taken, by the routine that would take a product
  of that depth alone, into a matrix of their own, and one pass adds
  them. That reads and writes the product and its errors twice where
  the micro-kernels would once; it costs a tenth to a sixth of a long
  product's time, which is what compensating within them cost when it
  was tried, so it stays, every path serving unchanged.
- **The workspace grows by two matrices of the product's size**, the
  block's sums and the errors, which the plan asks for and the context
  brings.
- **The routines that take a product by one path refuse a sum that is
  to be compensated**: that is the entry's to arrange, and a caller that
  went round it would be given blocks added one after another in
  silence.
- **Tested**: orders compensated from two and three blocks, and
  `Normal`'s own, against the scalar backend's bytes, with every kind of
  value; a sum that overflows gives the infinity, which fails with the
  check taken out; and each level's mean error at 4,096 products within
  three quarters of what it is without.

How much it costs, as a ratio of time to the same order without,
vectors of 512 bits: 1.11 to 1.16 for `Normal`, 1.05 to 1.3 for `High`,
1.01 to 1.1 for `Higher`, at 2,048 to 8,192 products summed.

## A matrix by a vector takes its sums in eight lanes

A fused product of one column and no more than 128 rows, whose sums are
of 8 to 128 products, at every level but `Highest`: the first order the
levels choose by a product's shape and not by the length of its sums
alone.

- **The order is `S8`, stripes**: eight lanes along the sum, lane 0 the
  products 0, 8, 16 and on, each lane added one after another from
  nothing; then the lanes added the halves together, and again, and the
  two that are left. `SummationKind.Stripes`, with the lanes where the
  other kinds have a part's length; any power of two is an order, and
  eight in one block is the one with a routine, the scalar backend
  taking every other.
- **It is nearer than the levels ask there.** The mean error over the
  size of the products, values from 0 to 1:

  | Products summed | `Normal`'s parts | `High` | `Higher` | `S8` |
  |---|---|---|---|---|
  | 8 | 7.0e-17 | 7.0e-17 | 7.0e-17 | 6.1e-17 |
  | 32 | 1.25e-16 | 6.7e-17 | 6.5e-17 | 6.2e-17 |
  | 64 | 1.7e-16 | 7.5e-17 | 6.5e-17 | 6.5e-17 |
  | 128 | 2.3e-16 | 6.9e-17 | 6.2e-17 | 6.7e-17 |
  | 256 | 1.75e-16 | 6.9e-17 | 6.3e-17 | 7.3e-17 |
  | 1,024 | 1.05e-16 | 6.4e-17 | 6.4e-17 | 1.03e-16 |

  A lane is a sum of an eighth of the products one after another, so
  its error grows with the length: from 256 products `Higher` is the
  nearer, and at 1,024 `High` too, which is where the order stops being
  taken. Below eight products a lane has one, the products are rounded
  apart and then added, and one sum from end to end is the nearer. That
  much is of the arithmetic and the same on every machine.
- **It is faster than any other there**, since a product of one column
  has one sum for each row, and parts keep one under way for a vector
  of rows, which waits out each operation before the next. Eight lanes
  are eight sums under way. Against `Normal`'s parts, one process, in
  turn: a product of one element and 64 products 0.45 of the time; 16
  rows by 16, 0.68; 64 by 64, 0.50; 128 by 64, 0.54. `Higher`'s cascade
  took four times `Normal`'s time on the one element, so there the
  order is nine times the faster.
- **Taller products keep their orders.** At 200 to 300 rows the lanes
  took about `Normal`'s time, and from 384 rows a fifth more, up to 1.7
  times at 512 rows, where the columns of the first matrix lie a whole
  number of pages apart: such a product waits on memory, and eight
  lanes read eight columns at once. That limit is of the machine
  measured on, and is a constant all the same, so that a level gives
  one result everywhere; a later version may move it.
- **The vectors go along the rows**, each vector of rows keeping eight
  sums, one a lane, written once for each width as the very small
  products' loops are, the rows that fill no vector under a mask. Along
  the sum, with the first matrix's rows copied to lie one after
  another, gave the same bits when tried, and is the faster for a
  product of one row: left to do, with that shape.
- **A product stays one that its parts need not agree with**: the same
  row by the same column gives the bits of `S8` here and of the
  level's own order in a product of more columns. A plan that chooses
  by the length alone is what a host that divides a product asks for,
  [`docs/planned/optimization.md`, *The
  planner*](../planned/optimization.md#the-planner).
- **Tested**: the scalar backend's stripes define the order; the
  routine against its bytes at every shape of the orders' tests, in
  vectors of each width, and by the entry, which gives every other
  count of lanes and every sum of several blocks to the scalar backend;
  the routines of the other orders refuse it. Adding the lanes in
  another order fails 288 cases.

## `Highest` keeps every rounding error of a sum

The order `D2`, Ogita, Rump and Oishi's Dot2: the last of the four
levels.

- **Each product's own rounding error is worked out**, exactly, by a
  product and a sum in one rounding, the product subtracted from itself
  unrounded; **and each addition's**, by Knuth's TwoSum. Both are added
  to the errors so far, and the errors to the sum at the end. What is
  left is the last rounding: as near as if the sum were taken in twice
  the precision. On sums that cancel it keeps the digits every other
  order loses.
- **A sum that is an infinity or not a number is given as it is**, with
  no error added, as a compensated one is.
- **A sum is one chain from end to end, so it has no parts to choose**;
  the product is still taken in blocks, of 256 products and 256 rows,
  each element's sum so far kept in the product and its errors in a
  matrix beside it from one block to the next, which changes no bit.
- **Plain loops, a vector of rows at a time, four columns at once**, in
  vectors of 512 bits where the platform uses them and then narrower.
  Each block of the first matrix is copied together first: read where it
  lies, a tall matrix gave a page of memory to almost every step, and
  the product took twice as long.
- **Its workspace is the matrix of errors and that block**, which the
  plan asks for.
- **Tested**: against the scalar backend's bytes at every shape of the
  orders' tests and with every kind of value, in rows of either width
  whatever the platform has; a sum that overflows gives the infinity;
  and against the exact referee, a mean error within four fifths of
  `Higher`'s on values of one sign and within half where they cancel,
  and a largest error no larger.

How fast: 8 to 11 times `Normal`'s time with vectors of 512 bits, 6 to
10 with those the platform chooses; 3 to 4 at 8 by 8 by 8. That is what
the arithmetic costs, and no tile will change it much: a vector of
products takes eleven operations here to keep its errors, where
`Normal` takes one. A tile packed as the other levels' are came to 4 to
7 when it was tried, but against a `Normal` slower than the one built
since.

## The kernel takes vectors of 512 bits where the processor has them

- **The platform's preference is not the processor's ability.** On
  processors that slow their clock a little under vectors of 512 bits
  the platform prefers 256, and `Vector512.IsHardwareAccelerated` says
  no; `Avx512F.IsSupported` says yes, and code that asks for vectors of
  512 bits is compiled to them all the same: the micro-kernel came out
  as 28 fused operations on registers of 512 bits with no setting made.
- **The kernel asks the processor**, `FortranKernelVectors.HasWide`: the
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
- **A context says the same for itself, and the level of fused
  arithmetic**: `FortranContextOptions.Kernel` has
  `MaxVectorBitWidth` and `FusedArithmeticAccuracy`, each left unset
  for what the process says above.
  - **Settled as the context is made, and the same for its life**:
    `FortranKernelSettings`, which the planner takes with a routine's
    sizes, so that no routine of the kernel asks the process anything.
    Whoever wants another makes another context. A level that is none
    there is, or fewer bits than none, is refused there.
  - **Whether arithmetic is fused stays the process's**: generated
    code has that choice written into it, and a context cannot split
    it.
  - **What it costs**: a product's plan read a constant of the process
    before and reads the context's settings now, once for each product
    and in no loop. The race of the benchmarks tool, the build before
    against the build after, three times: every ratio from 0.98 to 1.04
    at 8 by 8 by 8 as at the larger shapes, but one of 1.08 in one run
    that was 0.96 and 1.00 in the others.
  - **Tested**: what the options give and leave to the process; that
    each level plans its order, a cap below any vector the scalar
    backend, and a cap of 128, 256 or 511 bits no wider vector; that a
    context capped at none, 128, 256 and 512 bits gives the same bytes,
    and one that takes no vectors no workspace.
- **Measured by the race of the benchmarks tool**, the build before
  against the build after, no setting made, as a ratio of time: from
  0.42 to 0.58 for every arithmetic at 64 by 56 by 64 and at 256 by 252
  by 256; the same at 8 by 8 by 8, which takes no vector so wide, but
  for `Highest`, 0.77.
- **The micro-kernels are written for each width by name**, 128, 256
  and 512 bits, by the generator, from one text in which only the
  number in the vectors' names differs; `MicroKernelShape` lists the
  tile of each. Before, the narrower ones were written in the vectors
  whose width the platform chooses, so a width could not be asked for,
  nor the 128 bits of Arm tried on a machine of 256. The loops that are
  no micro-kernel, those of a small product, of the strict tiles and of
  `Highest`, are still in the platform's own vectors below 512 bits,
  and are to follow.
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
  - **Nothing changed in speed or in bits** at 256 bits by the race of
    the benchmarks tool, the build before against the build after,
    every ratio from 0.99 to 1.02 and every mean error the same.
- **Tested**: how the setting and the variable are read and what is
  refused; that with nothing set the kernel follows the processor.
  Every routine's bytes are held to the scalar backend's in
  micro-kernels of each of the three widths, whatever the machine.

## Where the kernel stands beside compilers and libraries

A snapshot: one machine, one day, every contender as it was then and
built for speed on that machine. It is taken again when the kernel
changes much, and what the sections above measured along the way stays
where it was measured.

- **What ran**, on 2026-12-20, on an Intel Xeon Gold 6230 under Windows
  Server 2025, every contender held to one thread:

  | Contender | Version | Built or called with |
  |---|---|---|
  | The kernel | this repository at commit `4d22285`, .NET SDK 10.0.404 and runtime 10.0.15, a release build | the default settings, which are strict arithmetic; and fused arithmetic at each level |
  | gfortran, the reference compiler | GNU Fortran 16.2.0, MinGW-W64 | `-O3 -march=native` |
  | ifx | Intel Fortran Compiler 2026.2.0 | `/O3 /QxHost`; and the same with `/Qopt-matmul`, which gives `MATMUL` to its library |
  | oneMKL | Intel oneMKL 2026.3 | `DGEMM`, its sequential layer |
  | BLIS | commit `1906115` | `DGEMM`, the configuration `skx`, without threads |
  | OpenBLAS | commit `586784f`, 0.3.34 in development | `DGEMM`, `TARGET=SKYLAKEX`, without threads |

- **What was timed** is the whole of each: one source,
  `C = MATMUL ( A, B )` in double precision, translated and compiled
  for the kernel and compiled by each compiler, and each library called
  with the same matrices. In one process every contender runs in turn,
  fifteen rounds, and a contender's figure is the middle one of its
  times over the reference compiler's of the same round. Each
  configuration of the kernel had a process of its own beside all the
  others, and all of it was done twice: two runs of each configuration
  and ten of each outside contender.
- **The reference compiler's own time moved** from one process to the
  next, by up to a third on the larger products, and carried every
  figure of that process with it. So each figure is taken against the
  five other outside contenders of its process together, and brought
  back to the reference compiler by what those five came to over the
  ten runs. So taken, the kernel's two runs differ by 3 parts in 100 or
  less at most shapes and by 8 at the most; an outside contender's ten
  by up to 15. A difference smaller than that between two columns is
  not one.
- **Time, over the reference compiler's**, which is 1:

  | Rows by columns by products summed | Strict | `Normal` | `High` | `Higher` | `Highest` | ifx | ifx, to its library | oneMKL | BLIS | OpenBLAS |
  |---|---|---|---|---|---|---|---|---|---|---|
  | 3 by 3 by 3 | 1.2 | 1.2 | 1.2 | 1.3 | 2.9 | 1.5 | 4.0 | 3.7 | 120 | 1.0 |
  | 8 by 8 by 8 | 0.38 | 0.34 | 0.35 | 0.35 | 1.3 | 0.52 | 1.6 | 0.89 | 29 | 0.31 |
  | 16 by 16 by 16 | 0.30 | 0.24 | 0.25 | 0.26 | 1.5 | 0.46 | 0.64 | 0.30 | 7.1 | 0.15 |
  | 1 by 1 by 64 | 0.84 | 0.55 | 0.56 | 0.58 | 2.7 | 1.2 | 1.6 | 0.77 | 1.4 | 0.85 |
  | 64 by 1 by 64 | 0.50 | 1.0 | 1.0 | 1.0 | 4.4 | 1.1 | 0.73 | 0.53 | 1.1 | 0.34 |
  | 1 by 64 by 64 | 0.20 | 0.17 | 0.17 | 0.25 | 1.2 | 0.27 | 0.26 | 0.043 | 0.068 | 0.045 |
  | 64 by 56 by 64 | 0.57 | 0.40 | 0.45 | 0.50 | 3.4 | 0.80 | 0.45 | 0.30 | 0.78 | 0.26 |
  | 256 by 252 by 256 | 1.1 | 0.65 | 0.71 | 0.83 | 6.4 | 1.5 | 0.60 | 0.53 | 0.58 | 0.55 |
  | 1,024 by 1,020 by 32 | 0.49 | 0.38 | 0.34 | 0.42 | 3.1 | 0.89 | 0.49 | 0.21 | 0.29 | 0.32 |
  | 1,024 by 1,020 by 1,024 | 1.1 | 0.60 | 0.66 | 0.79 | 6.6 | 1.7 | 0.56 | 0.52 | 0.56 | 0.53 |
  | 512 by 510 by 8,192 | 1.1 | 0.72 | 0.78 | 0.92 | 6.6 | 1.7 | 0.56 | 0.56 | 0.61 | 0.55 |

- **How near each comes**: the mean error of an element over the size
  of its products, a product of 32 rows by 28 columns, values from 0 to
  1, against each sum worked out exactly:

  | Products summed | Strict | `Normal` | `High` | `Higher` | `Highest` | gfortran | ifx | ifx, to its library | oneMKL | BLIS | OpenBLAS |
  |---|---|---|---|---|---|---|---|---|---|---|---|
  | 32 | 1.2e-16 | 1.2e-16 | 6.8e-17 | 6.3e-17 | 4.1e-17 | 6.1e-17 | 1.2e-16 | 1.2e-16 | 1.2e-16 | 1.2e-16 | 1.2e-16 |
  | 256 | 3.3e-16 | 1.7e-16 | 6.9e-17 | 6.4e-17 | 4.2e-17 | 7.5e-17 | 3.3e-16 | 3.3e-16 | 3.3e-16 | 3.3e-16 | 3.3e-16 |
  | 1,024 | 6.1e-16 | 1.0e-16 | 6.6e-17 | 6.3e-17 | 4.1e-17 | 6.6e-17 | 6.1e-16 | 2.5e-16 | 2.5e-16 | 1.8e-16 | 6.1e-16 |
  | 4,096 | 1.3e-15 | 5.6e-17 | 4.2e-17 | 4.1e-17 | 3.9e-17 | 8.5e-17 | 1.3e-15 | 1.4e-16 | 1.5e-16 | 1.2e-16 | 1.4e-16 |

  With values from -0.5 to 0.5 the columns stand in the same order, and
  `Highest` comes three to four times nearer than any other.
- **Strict arithmetic costs what the reference compiler's library
  does** on a large product, 1.1 of its time, and less than ifx's own
  loops, which take 1.5 to 1.7; it is the only column that gives the
  textbook's bits, and its error is the textbook's, growing with the
  length of a sum. On the smaller products it takes 0.20 to 0.57 of the
  reference compiler's time, but for the smallest and for a product of
  one element.
- **`Normal` is within 7 to 30 parts in 100 of the libraries** on the
  large products: 0.60 against 0.52 to 0.56 on the square one, 0.72
  against 0.55 to 0.61 on the deepest. From 256 products it is nearer
  than oneMKL, BLIS and OpenBLAS, by 2 times or so and by up to 6; at
  32 it has their error.
- **`High` and `Higher` have the reference compiler's error**, which is
  the least of the outside contenders at every length, at 0.66 to 0.92
  of its time on the large products. `Highest` is the nearest
  throughout, at 1.2 to 6.6 times its time.
- **Where the kernel is behind**, each booked in
  [`docs/planned/optimization.md`, *Measurements still to
  make*](../planned/optimization.md#measurements-still-to-make):
  - **3 by 3 by 3**: a fifth more than the reference compiler, which
    writes so small a product in line, and than OpenBLAS.
  - **16 by 16 by 16**: twice OpenBLAS's time, whose tiles there are
    the larger.
  - **A matrix by a vector, fused**: twice the strict routine's time,
    and three times OpenBLAS's. The eight lanes halved what the levels
    took there before, and the strict tiles, of four vectors of rows,
    are still ahead of them.
  - **A vector by a matrix**: up to four times the libraries' time, which
    take their vectors along the sum.
  - **A wide product of short sums**, 1,024 by 1,020 by 32: 0.34 to
    0.38 against oneMKL's 0.21.
- **BLIS is not made for the smallest products**, which it packs as it
  does the large; its figures there say so and nothing else of it.
- **One contender needed a larger stack than a thread is given**; the
  race ran on a thread with one of 512 MB for it. [*The kernel's
  workspace is the caller's*, above](#the-kernels-workspace-is-the-callers-and-a-context-takes-it-from-its-heap), has what
  the kernel keeps there.

## Made fast on one machine, and one result on every machine tried

The kernel was measured and tuned on one processor. What it gives was
then checked on others, which is a different claim and the only one made
of them.

- **Every size and limit in the kernel was measured on one machine**, an
  Intel processor of the Cascade Lake generation with vectors of 512
  bits: the tiles, the depth of a block, where packing begins, where a
  small product leaves the plain loops, how tall a matrix by a vector
  takes its lanes.
- **For other machines those are carried over, not measured.** The tile
  for vectors of 256 bits was measured on the same machine with its
  wider vectors switched off; the tile for 128 bits is that one,
  unmeasured; every limit is the same constant everywhere. Nothing here
  says how fast the kernel is on a processor of another make or
  architecture, and it may well be slower there than it need be.
  [`docs/planned/optimization.md`, *Measurements still to
  make*](../planned/optimization.md#measurements-still-to-make) lists
  what is known to want measuring.
- **What a machine gives was checked on every kind that could be had**,
  by a probe run on the hosted runners of the repository's host: for
  strict arithmetic and for each level of fused, with a context held to
  vectors of none, 128, 256 and 512 bits, in double and in single
  precision, over shapes that reach every routine, it works each
  product out and hashes its bits. Two things are held: that every
  width gives one hash on one machine, and that every machine gives the
  same.

  | Processor | System |
  |---|---|
  | Intel Xeon Gold 6230, the machine all else was measured on | Windows |
  | Intel Xeon 6975P-C | Linux |
  | Intel, family 6 model 207 | Windows |
  | AMD EPYC 7763, which has no vectors of 512 bits | Linux |
  | AMD, family 25 model 17 | Windows |
  | Arm Neoverse-V3 and Neoverse-N2 | Linux |
  | Arm, two models as a runner of Windows names them | Windows |
  | Apple M1 | macOS |
  | s390x, emulated, which keeps the most significant byte first | Linux |

  All agreed, over three runs, at the commits of the kernel as it took
  its lanes and as it is now. On the first machine the same hashes came
  with its vectors of 512 bits switched off, and with every vector
  instruction switched off, where the platform works fused arithmetic
  out in software.
- **What that does not show.** The emulated machine took the shapes
  that reach every routine but the packed ones, to keep to the time a
  runner is given, and ran another build of the platform than the
  others; a machine of that byte order in the flesh was not had. A
  processor not in the table was not tried. And agreeing in bits says
  nothing of speed.
- **The probe is kept apart from this repository**, with others of its
  kind, and is run by hand against any commit of this one. It is to
  become a check of this repository's own, run at the checkpoints the
  tests on the other byte order are.
