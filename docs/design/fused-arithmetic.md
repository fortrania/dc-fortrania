# Fused arithmetic

What the runtime's kernel does where a program chooses fused arithmetic:
a product and its sum rounded once, a long sum taken in parts, and a
level that says how near the result is to come. One of the parts of the
design, which [`DESIGN.md`](../../DESIGN.md) lists. The kernel itself,
its strict arithmetic and what both share are in
[`optimization.md`](optimization.md); what is planned is in
[`docs/planned/optimization.md`](../planned/optimization.md).

## Fused arithmetic rounds a product and its sum once, and takes a long sum in parts

`FusedArithmetic<T>`, which a process chooses, as
[`docs/planned/optimization.md`, *Choosing the arithmetic, and what runs
it*](../planned/optimization.md#choosing-the-arithmetic-and-what-runs-it)
has it. Built for `MATMUL` of reals of either precision; integers, whose
products are exact, keep to strict arithmetic whatever is chosen.

- **A product and its sum are one operation**, rounded once: the
  platform's `FusedMultiplyAdd`, of one value and of vectors of each
  width, one instruction where the processor has it. Where it has none
  the platform rounds once all the same, in software and slower, and
  the bits are the same: [*Made fast on one machine, and one result on
  every machine
  tried*](optimization.md#made-fast-on-one-machine-and-one-result-on-every-machine-tried).
- **Fusing alone comes no nearer the exact result; a long sum taken in
  parts does.** A dot product's error is the rounding of its running
  sum, once a step in either arithmetic, and the rounding of each
  product that fusing saves is small beside it: measured, fused without
  parts was within one part in a hundred of strict, sometimes nearer
  and sometimes not. With parts, each summed from nothing and then
  added, the error of a sum grows with the length of a part and the
  number of parts, and not with the whole length: over a thousand
  products of values from 0 to 1, parts of 64 left a mean error of
  9.4e-17 where strict left 6.5e-16. So a fused sum is taken in an
  order, the one its level names: [*A fused product takes each sum in
  the order its level
  names*](#a-fused-product-takes-each-sum-in-the-order-its-level-names).
- **An order never follows the width of a vector**, nor anything else
  of the machine: a level gives the same bits on every machine and
  every backend, which the tests hold, and [*Made fast on one machine,
  and one result on every machine
  tried*](optimization.md#made-fast-on-one-machine-and-one-result-on-every-machine-tried)
  has where it was checked. What is promised of it is in
  [`docs/planned/planner.md`](../planned/planner.md).
- **A sum taken in an order has routines of its own**, which take the
  order as a value, and the routines of the textbook's order know
  nothing of parts. A constant of the arithmetic's structure that the
  loops asked, tried first, left every routine holding both orders.
- **Which arithmetic a product takes is its level's**, `ArithmeticAccuracy`:
  `Basic` is strict arithmetic, the plain loop's result to the bit, and
  every level above it fused. The planner reads the level once, as a
  product is planned, and the plan names the backend's routine built
  for the arithmetic, whose loops never see a setting.
- **What is set against the reference compiler says `Basic`**, since a
  kernel takes `Higher` where nobody says: the runtime's tests and the
  translator's, by their projects' settings, a test holding that the
  setting wins over the environment; and the programs the conformance
  tool translates, by the project it writes for each.
- **Tested**: under fused arithmetic as under strict, the SIMD backend
  gives the scalar backend's bytes, at every shape the kernel's tests
  take and over values of every kind, with vectors of either width and
  with none; a product and a sum whose two roundings give zero give the
  one rounding's -2^-60; and against an exact referee, which works the
  sums of products out in whole numbers of any size, fused arithmetic's
  mean error and largest over the tests are no larger than strict's, and
  over sums of a thousand products less than half of them. Taking the
  parts away fails the last.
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

- **The level is `ArithmeticAccuracy`**, five of them: `Basic`, the
  plain loop's, and `Medium`, `High`, `Higher` and `Highest` above it.
  It is the kernel's options', and `Higher` where nobody says. The
  runtime reads what the process names once, on its own side:
  the application's setting `Fortrania.KernelArithmeticAccuracy`, and
  where that is unset or empty the environment variable
  `FORTRANIA_KernelArithmeticAccuracy`, in any case. A
  context may say its own, [*The kernel takes vectors of 512 bits where
  the processor has
  them*](optimization.md#the-kernel-takes-vectors-of-512-bits-where-the-processor-has-them).
- **A level is named, and a name that is none stops the first routine
  that asks**, saying which of the two held it. A misspelt level taken
  for the default would give other bits than were asked for and say
  nothing. A number is refused too, though the levels have numbers to
  keep their order, 0 for `Basic` and 2 to 5 above it with one kept
  free between: a setting names a level, and the numbers are for
  programs compiled against them, for which they are never changed. Each name is compared whole, since the platform's
  own reading of an enumeration takes numbers and lists of names.
- **The order is `SummationOrder`**, five numbers: the kind, of parts,
  tiers, a cascade, stripes or compensated; the length of a part; of a group; the
  depth of a block; and from how many blocks their adding is
  compensated. It is written as the plan's code and read back from it,
  `T16-64.k256.c8`, and a text that is no code is refused whole: a
  length with a sign or a space, tiers whose group is not a whole
  number of parts, a suffix twice or out of its place.
- **`SummationOrder.Choose` gives a level's order for a product's
  shape**: `P128.k256.c8` for `Medium`; for `High`, `P8.k256.c8` up to
  64 products and `T16-64.k256.c8` above; `C8.k256.c8` for `Higher`;
  `D2` for `Highest`, which single precision takes another way, [*`Highest`
  takes the sums of single precision in
  double*](#highest-takes-the-sums-of-single-precision-in-double); and
  `S8` for the first three where the product is
  a matrix by a vector, [*A matrix by a vector takes its sums in eight
  lanes*](#a-matrix-by-a-vector-takes-its-sums-in-eight-lanes). It
  takes the level, the rows, the columns and the length, and nothing of
  the machine, which is what lets a level give the same bits
  everywhere.
- **Tested**: every kind's code written and read back to the same
  value; two dozen texts that are no code; each level's order at short
  and long sums; the setting before the variable, an empty one as
  unset, and what names no level refused with where it was said.

## A fused product takes each sum in the order its level names

`MATMUL` of reals under fused arithmetic. The order is
`SummationOrder.Choose` of the context's level and the product's shape, as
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
  `MatrixProduct.OrderedMicroKernels.g.cs`. A block's last part goes from
  the registers to the product, and a group's to the block's sum, never
  by way of memory.
- **What a cascade holds at a block's end is added a level at a time,
  for every sum of the tile at once.** Asked sum by sum, each level was
  asked about as often as the tile has sums, and a short block felt it:
  the whole of what a cascade cost over tiers of parts as long. Found
  by the benchmarks' ladder, where `Higher`, the default, took 1.85
  times `Medium`'s time at 33 to 64 a side.
  - **What it gained**, `Higher`'s time over `Medium`'s as each is
    planned, in one process, in turn, the old build and the new run one
    after another three times: from 1.84 to 1.58 at 32 a side, 1.70 to
    1.45 at 48, 1.59 to 1.35 at 64, 1.42 to 1.32 at 100, and 1.26 to
    1.30 down to 1.21 to 1.22 at 200 and 256. `High`, which has no
    cascade, read the same in both.
  - **On the tiles a cascade of parts of 8 now takes what tiers of
    parts of 8 take**, 0.95 to 1.00 of their time, from 1.04 to 1.20.
    What is left of `Higher`'s cost is its parts being short, and the
    tiles: in the plan.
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
- **Packing begins at 176 by 176 by 176 products in vectors of 512
  bits**, and at 128 a side in narrower ones. The 128 was found for the
  tiles, and stood when the plain loops took the sizes below it and a
  first matrix was copied onto the cache's lines. Found by the
  benchmarks' ladder, where `Medium` was furthest behind the libraries
  from 129 to 192 a side.
  - **What it gained**, a level's time over strict arithmetic's of the
    same product, each as planned, in one process, in turn, the old
    build and the new one after another three times. `Medium`: 0.76 to
    0.59 at 132 a side, 0.73 to 0.57 at 147, 0.69 to 0.59 at 160, 0.61
    to 0.56 at 175; 0.78 to 0.62 at 100 by 100 by 400, 0.93 to 0.63 at
    64 by 64 by 1,000, and 0.72 to 0.57 at 100 by 400 by 100.
    `Higher`, which the tiles take: 0.91 to 0.75 at 132, 0.87 to 0.77
    at 147, 0.82 to 0.75 at 160, 1.05 to 0.76 at 64 by 64 by 1,000;
    and 0.72 to 0.76 at 175, where it lost a twentieth.
  - **Tried at 192 a side and brought back**: at 188 a side, and at 150
    by 150 by 256 and 300 by 300 by 64, of about that volume, the
    loops took a twentieth longer than packing and the tiles a tenth.
  - **Narrower vectors are not measured again**: on the one machine,
    told to take 256 bits, the tiles took 0.87 to 0.95 of packing's
    time at 128 to 152 a side, which says the same of them, on a
    processor that is not theirs. In the plan.
- **A small product is read where it lies**, below that volume:
  a tile of 2 vectors of rows by 4 columns, each column of the
  second matrix by an address of its own, and the three shapes that take
  what it leaves.
- **Rows that fill no vector are read under a mask where they lie**,
  where the processor has one for such vectors, by micro-kernels of
  one vector of rows written for it: the tile's columns, and one. Their
  sums are a whole vector's, stored in a tile apart and copied out as
  an edge is.
  - **Before, they were padded with zeros to a vector, on the stack,
    for every block**, and that copy was the cost: a vector read and a
    vector stored for each step, beside four products and sums, where
    a part's sums wait on nothing of the part before.
  - **What it gained**, a vector of rows less one against a whole
    vector of the same storage, in one process, in turn, at 4 to 16
    columns of 64 to 1,000 products: padded, 1.5 to 2.6 times the
    whole vector's time in vectors of 512 bits and 1.2 to 2.2 in 256,
    most at the fewest columns; under a mask, 1.0 to 1.1, with one
    reading of 1.25. `High` and `Higher` alike.
  - **Where the processor has no mask they are padded still**, a
    vector at a time and stored as wide as the tile reads them: copied
    in smaller pieces, every vector the tile first read waited on its
    pieces.
  - **Found by the benchmarks**, beside a thin product: `Higher`, the
    default, is every product's level that nobody chose.
- **Rows that fill a narrower vector exactly take that vector**: four
  rows of doubles, or eight of singles, are planned in vectors of 256
  bits where the processor has 512, and half as many in 128. In the
  wider they were one vector half of zeros with half the sums under
  way: by 8 columns and 300 products the narrower took a fifth of the
  time for the doubles and half for the singles. Rows between keep the
  wider, which was the faster under its mask, by 1.1 to 1.8. A width
  changes no bit.
- **The packed areas are one workspace, the caller's to bring**, [*The
  kernel's workspace is the caller's, and a context takes it from its
  heap*](optimization.md#the-kernels-workspace-is-the-callers-and-a-context-takes-it-from-its-heap).
- **Tested**: each path, packed and in place, of each width of vector,
  and the entry that chooses, against the scalar backend's bytes: for
  the orders the levels take and for ragged ones, at sizes around the
  tiles, parts, groups and blocks, in both precisions, with values that
  are no number, infinite, or zeros of either sign; the tiers' cases
  fail where the definition forgets its groups. And each level against
  the exact referee: no further than strict arithmetic over the tests,
  `High` within four fifths of `Medium`'s error at a thousand products,
  `Higher` as near as `High`.
- **What a level costs**: on a large product `High` takes about 1.1
  times `Medium`'s time and `Higher` about 1.3, by the figures of
  [*Where the kernel stands beside compilers and
  libraries*](optimization.md#where-the-kernel-stands-beside-compilers-and-libraries).
  The orders' machinery, the tiles' sums set up and a tile at an edge
  copied in and out, is a tenth to three tenths of a microsecond a
  call, which doubled the time of a very small product, and is why
  such a one goes another way: [*A very small product is taken by plain
  loops*](optimization.md#a-very-small-product-is-taken-by-plain-loops).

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
- **Each block is planned in the vectors the whole was planned with**,
  and no wider. A plan says its vectors, and its workspace is what a
  block of those wants; a block planned afresh for the widest vectors
  the process has, where a context had asked for narrower, was a packed
  product of another tile and wrote past the workspace. A test takes a
  long sum at each width with a guard after its workspace.
- **The workspace grows by two matrices of the product's size**, the
  block's sums and the errors, which the plan asks for and the context
  brings.
- **The routines that take a product by one path refuse a sum that is
  to be compensated**: that is the entry's to arrange, and a caller that
  went round it would be given blocks added one after another in
  silence.
- **Tested**: orders compensated from two and three blocks, and
  `Medium`'s own, against the scalar backend's bytes, with every kind of
  value; a sum that overflows gives the infinity, which fails with the
  check taken out; and each level's mean error at 4,096 products within
  three quarters of what it is without.

How much it costs, as a ratio of time to the same order without,
vectors of 512 bits: 1.11 to 1.16 for `Medium`, 1.05 to 1.3 for `High`,
1.01 to 1.1 for `Higher`, at 2,048 to 8,192 products summed.

## A matrix by a vector takes its sums in eight lanes

A fused product of one column and no more than 128 rows, and one of one
row, a vector by a matrix, whose sums are of 8 to 128 products, at
every level but `Highest`: the first order the levels choose by a
product's shape and not by the length of its sums alone.

- **A short sum does not earn back what lanes are set up with**, so
  the shortest taken in lanes is 8 products where the column has 4
  rows and more, 16 with fewer rows and for a product of one row, and
  24 on one element. Against each level's own order, in one process:
  one element of 8 products took twice the time in lanes and one of 16
  a third more, level at 24; one row by 3 and by 8 columns of 8
  products a quarter and a sixth more, and three fifths to four fifths
  of it from 16; 3 rows by one column of 8 products two fifths more,
  where 4 rows and more were level or ahead from 8.

- **The order is `S8`, stripes**: eight lanes along the sum, lane 0 the
  products 0, 8, 16 and on, each lane added one after another from
  nothing; then the lanes added the halves together, and again, and the
  two that are left. `SummationKind.Stripes`, with the lanes where the
  other kinds have a part's length; any power of two is an order, and
  eight in one block is the one with a routine, the scalar backend
  taking every other.
- **It is nearer than the levels ask there.** The mean error over the
  size of the products, values from 0 to 1:

  | Products summed | `Medium`'s parts | `High` | `Higher` | `S8` |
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
  are eight sums under way. Against `Medium`'s parts, one process, in
  turn: 16 rows by 16, 0.68 of the time; 64 by 64, 0.50; 128 by 64,
  0.54.
- **A column's rows are taken two vectors at a time where the processor
  has 32 registers**, sixteen sums under way, each value of the vector
  spread once for both. Such a product waits on what it reads and not
  on its arithmetic: a vector of rows alone spreads each value again
  for every vector, and took 1.25 to 1.5 times the strict tiles' time
  from 32 rows to 128, where pairs take 0.5 to 1.05 of it. A routine
  of its own, as a
  second loop of that size in one routine slowed the first; and the
  rows two vectors do not fill are taken as before. Whether it is
  taken is the entry's to say and the routine's to be told, so that
  the tests take both ways on any processor.
- **Taller products keep their orders.** At 200 to 300 rows the lanes
  took about `Medium`'s time, and from 384 rows a fifth more, up to 1.7
  times at 512 rows, where the columns of the first matrix lie a whole
  number of pages apart: such a product waits on memory, and eight
  lanes read eight columns at once. That limit is of the machine
  measured on, and is a constant all the same, so that a level gives
  one result everywhere; a later version may move it.
- **The vectors go along the rows**, each vector of rows keeping eight
  sums, one a lane, written once for each width as the very small
  products' loops are, the rows that fill no vector under a mask.
- **A product of one row has its vectors along the sum.** Along the
  rows one row fills one element of a vector and leaves the rest idle;
  along the sum the eight lanes are the eight elements of a vector of
  512 bits, two vectors of 256 or four of 128, and the bits are the
  same.
  - **Four sums of vectors are under way**, of four columns where a
    sum's lanes fill one vector, of two where they fill two and of one
    where four: one alone would wait out each operation before the
    next. Columns that make no such group are taken as one, the first
    standing in for those not there.
  - **The row is read as elements one after another**, so one that lies
    further apart, a row of a matrix of more rows, is copied together
    first, on the stack up to 4,096 elements; a longer one goes to the
    scalar backend, as do elements so small that no vector holds as few
    as eight.
  - **The products past the last eight** are added each to its lane one
    element at a time, and the lanes to one as the scalar backend adds
    them, which a vector's elements stored to memory serve.
  - **It has no limit on its columns**, each being a sum of its own of
    two runs of elements that lie together.
  - **Against `Medium`'s parts, which it took the place of**, one
    process, in turn, in vectors of 512 bits: 0.27 of their time at 1
    row by 64 columns by 64 products, 0.35 at 200 columns by 100
    products, 0.46 at 16 by 32, 0.33 on one element of 64, and 0.78 at
    3 columns by 20. In narrower vectors it is not measured, and takes
    fewer columns at once.
- **A product stays one that its parts need not agree with**: the same
  row by the same column gives the bits of `S8` here and of the
  level's own order in a product of more columns, so the two are not to
  be compared for equality. The same product of the same shapes is one
  result on every machine; what is not held is that a thin product is
  a piece of a wider one.
  - **Where a part is the whole's**: under strict arithmetic always;
    at `Highest`, which takes one order whatever the shape; and at the
    other levels wherever neither product is of one row or one column,
    so two rows taken together are the whole's two rows.
  - **A sum written as a loop in the program is none of these**: fused
    arithmetic is the kernel's routines', and a loop is the textbook's
    products and additions, each rounded.
  - **A plan that chooses by the length alone** is what a host that
    divides a product asks for, and gives a part the whole's bits at
    every level: [`docs/planned/planner.md`](../planned/planner.md).
- **Tested**: the scalar backend's stripes define the order; the
  routine against its bytes at every shape of the orders' tests, in
  vectors of each width, and by the entry, which gives every other
  count of lanes and every sum of several blocks to the scalar backend;
  the routines of the other orders refuse it. Adding the lanes in
  another order fails 288 cases; along the sum, 56; and in the routine
  of two vectors of rows, 205.

## `Highest` keeps every rounding error of a sum

The order `D2`, Ogita, Rump and Oishi's Dot2: the last of the four
levels, as double precision takes it.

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
  vectors of 512 bits where the processor has them and then narrower.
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

How fast: 8 to 11 times `Medium`'s time with vectors of 512 bits, 6 to
10 with those the platform chooses; 3 to 4 at 8 by 8 by 8. That is what
the arithmetic costs, and no tile will change it much: a vector of
products takes eleven operations here to keep its errors, where
`Medium` takes one.

## `Highest` takes the sums of single precision in double

`MatrixProduct.MultiplyWidened`, the routine `Widened`: what `Highest`
is for `REAL`, on either backend.

- **A product of two singles is exact in a double**, 24 bits by 24 in
  53, and a sum of them there carries 29 bits more than its result. So
  the matrices are converted, the doubles' product taken in the order
  `Medium` has for the product's sizes, and each sum rounded to a single
  once. The plan's order is that order.
- **It came nearer than `D2` in singles, and sooner.** Against the
  doubles' `D2` rounded, on products built so that their sums cancel,
  it gave the nearest single in all but a few elements in a hundred
  where `D2` in singles missed up to nine in ten of a product's, and
  its largest error was the smaller at every shape tried. It takes 1.6
  to 3.4 times `Medium`'s time for singles from 16 to 1,024 a side,
  where `D2` took 3.5 to 12; and 2 to 6 below, where planning and
  converting are most of it, against `D2`'s 3.5 to 5.
- **A block of rows by a block of columns at a time**, two megabytes of
  each matrix as doubles, which divides the product by its elements and
  changes no bit: each block's product is planned for its size in the
  order of the whole, every routine giving its order's bits. The
  workspace is the three blocks, of each matrix and of the product,
  and what the doubles' routine wants: each block as large as the
  product needs and no larger than two megabytes, so 400 bytes at 3 a
  side, a quarter of a megabyte at 100, and 4 to 8 megabytes from 512
  a side on, whatever the matrices. Blocks of half a megabyte took
  half as long again at 1,024 a side, the doubles' routine being given
  too little at a time.
- **Rows that lie apart are read with their step as they are
  converted**, so a section costs nothing more.
- **The smallest products are taken where they lie**, an element at a
  time, up to 64 products whose sums are each one part: converting and
  planning cost such a product more than its sums.
- **An overflow is the doubles' sum rounded**: a sum past the largest
  single is an infinity, as it is past it, and what is no number stays
  none.
- **Tested** against the doubles' sums by the scalar backend, each
  rounded: at shapes from one element to a packed product, in several
  blocks and in one, in vectors of each width and in none, with rows
  that lie apart and backwards, and with values that are no number,
  infinite, or whose product overflows.
- **A matrix by one vector is left behind**: 5 to 9 times `Medium`'s
  time, as converting the matrix costs more than its products. A loop
  that converts as it reads is planned.

## A level has a ceiling: the longest chain of a sum

What a level promises of a sum's error whatever the values, and so
what a level may be chosen by.

- **The ceiling is the longest chain**: the most operations that round
  which any one product's share of a sum passes through, from the
  product to the result. A sum's error is no more than the chain times
  half a unit in the last place of the type, 1.1e-16 for double
  precision and 6.0e-8 for single, of the sum of the products' sizes:
  to the first order, and where nothing underflows. It is the bound of
  the textbooks, Higham's, read for an order.
- **A product and its addition round once**, so a part of so many
  products is a chain of as many. Parts, groups and blocks added one
  after another each put one addition on the path of the first of
  them. A cascade puts one for each level a part is carried through
  and one for each sum held beside it at the end. Eight lanes put
  three.
- **The chain does not go on growing with the sum.** Blocks whose
  additions keep their rounding errors put one rounding on every path,
  the adding of the errors at the end, however many they are: so a
  level's chain is longest at seven blocks, the most whose additions
  are not compensated, and shorter from the eighth on.

| Products in a sum | Strict | `Medium` | `High` | `Higher` | `Highest` |
| --- | --- | --- | --- | --- | --- |
| 16 | 16 | 16 | 9 | 9 | 1 |
| 64 | 64 | 64 | 15 | 11 | 1 |
| 128 | 128 | 128 | 20 | 12 | 1 |
| 256 | 256 | 129 | 22 | 13 | 1 |
| 1,024 | 1,024 | 132 | 25 | 16 | 1 |
| 1,792, seven blocks | 1,792 | 135 | 28 | 19 | 1 |
| More than 1,792 | as many | 130 | 23 | 14 to 17 | 1 |
| **Any number** | as many | **135** | **28** | **19** | **1** |

- **Strict arithmetic has no ceiling**: its sum is one chain from end
  to end, a product rounded and then each addition, as the language
  defines it. The table has it to be compared with.
- **A matrix by a vector and a vector by a matrix, in lanes**, have a
  chain of 4 to 19 for their sums of 8 to 128 products, which is within
  each level's ceiling.
- **`Highest` has the rounding of the result and no chain.** Its error
  is half a unit in the last place of the sum itself, and beside that
  the square of the number of products times the type's half unit, of
  the sizes: at a million products of double precision, 1e-20 of them.
  In single precision the sum is taken in double, so the error is half
  a unit of the single result and `Medium`'s chain of double precision
  beside it.
- **The ceiling is of the sizes, not of the result.** Where a sum
  cancels, the result is smaller than the sum of its products' sizes
  by as much, and its own digits are lost by as much, at every level
  but `Highest`. And it is a ceiling: roundings fall either way, and
  what is measured is nearer the square root of the chain.
- **A cascade's last block is looked at for itself.** A block that is
  not full may hold more sums at its end than a full one, and so have
  the longer chain: 248 products at `Higher` have 16 where 256 have 13.
- **`SummationOrder.GetLongestChain` gives it**, for an order and a
  length.
- **Tested**: against a count taken step by step through each order's
  definition, at every length to 2,600 and some far past, for the
  levels' orders and a dozen others; each level's chain at the lengths
  of the table; that no shape passes a level's ceiling and one reaches
  it; and that no element of products of four shapes at twenty lengths
  lies farther from its exact sum than its chain allows, on sums that
  cancel, sums of one sign and factors of many sizes. A chain said too
  short was caught by the last.
