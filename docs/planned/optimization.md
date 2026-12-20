# Optimization: what is planned

What compilers do to make a program faster, set against what the
translation does, and what is to be done of each. One of the parts of what
is planned, which [`PLANNED.md`](../../PLANNED.md) lists. What is built of it,
the kernel and its product of matrices, is in
[`docs/design/optimization.md`](../design/optimization.md), where the
reasoning of each part moves when it is built.

The kernel these plans lean on, the part of the runtime written for
several elements at once, is planned in [`language-90.md`, *Speed,
afterwards: the kernel*](language-90.md#speed-afterwards-the-kernel).

## Two kinds of arithmetic, and the rule between them

- **Strict arithmetic is as fast as it can be made, and gives the
  textbook's bits.** Every operation is rounded where the program writes
  it, a sum is taken from nothing in the order the definition has, and
  parentheses are kept. That is also what the reference compiler gives
  without optimization, or where it writes an operation in line, which
  is what every result here is set against. Anything that keeps those
  bits belongs here, and is what every program gets: blocking
  for the cache, many elements at once where each is worked out alone,
  loops taken in another order where every element still sees its
  operations in the same one.
- **Fused arithmetic may change the last bits** for speed and, where it
  can, for accuracy: a product and a sum in one rounding, a sum taken in
  several parts at once. Measured on `MATMUL`, the reference compiler's
  library, which does both, came nearer the exact sum than the
  textbook's order, by a factor that grew with the length summed, about
  four at a thousand.
- **It is to become the default**, as the platform uses the instructions
  a processor has without being asked, once its routines are built and
  measured. A program is then given the textbook's bits by choosing
  strict arithmetic, and whatever is set against the reference compiler
  chooses it: the comparisons of the libraries translated, the tests of
  the translator, and the programs tried against the reference
  compiler's. Until then strict arithmetic is the default.
- **Each is set against one thing, and the two make a chain.** The
  reference compiler's optimized build has no one answer to match: its
  digits are its processor's and its options'. So:
  - **Strict arithmetic is set against the reference compiler**, bit for
    bit, as everything here is, and [`VARIANCES.md`](../../VARIANCES.md)
    has every place it is not. Numbers are compared there in strict
    arithmetic.
  - **Fused arithmetic is set against strict arithmetic**, both measured
    against the exact result by the exact referee the kernel's plan has.
    It is to come at least as near: its mean error over the tests no
    larger, its largest no larger, and its bound no larger where one is
    known. Some elements may come out further than strict arithmetic's
    while the whole comes nearer; that is what nearer means for a sum.
  - **So a routine of fused arithmetic is no variance**: nearer than
    strict arithmetic is nearer than the reference compiler without
    optimization. What it does and how near it came is its design, in
    `docs/design/optimization.md` when it is built.
  - **The libraries translated judge it too, by their own tests.**
    Before fused arithmetic becomes the default, every test a library
    translated passes with strict arithmetic passes with the fused one:
    the toolkit's test families, each with the tolerance its authors
    chose, and the test programs of the linear algebra routines, each
    with its threshold on the ratio of a residual. There is no one
    number of digits that makes a result as good as another; those
    tests say what is good enough for what each library computes, and
    catch what a mean over a routine's tests hides. They are run where
    the libraries are, by hand, as they are today.
- **What nearness does not settle is written down.** A value that is not
  a number, an infinity, the sign of a zero, and where a result
  overflows or comes out too small for the type, are strict
  arithmetic's in fused arithmetic too. Where they cannot be, a product
  and a sum in one rounding that does not overflow where the product alone
  would, say, it is written in the routine's design; and it is a row of
  `VARIANCES.md` where a program could count on what the reference
  compiler does there.
- **A trade between speed and accuracy is written down too**: a routine
  that gives up speed for accuracy, or for the same digits on every
  machine, or accuracy for speed, if one ever should. Each is in the
  routine's
  design, with what it gave up, measured; and where the reference
  compiler makes the same trade, or the other, by which option, that is
  set beside it, as this file sets its options beside what is planned.
- **It falls back where the processor lacks an instruction**, as the
  platform's own routines do, asking whether the instruction is there
  and taking the scalar backend where it is not. A narrower register,
  or none, costs speed. A product and a sum without the instruction are
  taken in one rounding all the same, as built: the platform's
  `Math.FusedMultiplyAdd` does it in software where the processor
  cannot, slower and as near. Since fused arithmetic promises no bits,
  two roundings there, faster and a little further, are allowed as
  well; which is taken is settled by measurement when such a machine is
  met. The processors without
  the instruction are few: every one of 64-bit ARM, those of the x64
  architecture made since 2013, and IBM's of the z family that the
  platform runs on all have it.
- **A program chooses its arithmetic as it runs**, by one switch the
  process reads once: [*Choosing the arithmetic, and what runs
  it*](#choosing-the-arithmetic-and-what-runs-it). The other way tried, a
  class of the runtime's that derives from `Fortran` and hides some of
  its members, taken in by a second `using static` line, chooses when
  translating, so a library translated once could not be judged in both
  kinds of arithmetic.
- **Neither changes what the language fixes.** What a program is
  told by its results beyond their last bits, a count of calls, a sign,
  a not-a-number, is the reference compiler's without optimization, or
  a row of [`VARIANCES.md`](../../VARIANCES.md).

## Choosing the arithmetic, and what runs it

Two things are chosen apart: which bits a routine gives, its arithmetic,
and what works them out, its backend. The arithmetic is a guarantee, and
the program's to choose; the backend is speed alone, and the platform's.
Compilers join the two in one option, as `-Ofast`, ifx's default and
nvfortran's `-fast` do, which is where their surprises come from; and
there is no level of optimization to choose here, since strict
arithmetic is always as fast as its bits allow.

- **Strict arithmetic guarantees the textbook's bits.** Every operation
  IEEE 754 defines, the four of arithmetic and the square root among
  them, is rounded once, where and in the order the program writes it,
  parentheses kept, and a sum is taken from nothing in the definition's
  order. The language lets a compiler take more freedom than that;
  strict arithmetic takes none of it. Where IEEE 754 leaves a result
  open, as it
  does the mathematical functions, the reference compiler's result is
  the one set against, and [`VARIANCES.md`](../../VARIANCES.md) has
  where it is not met.
- **Fused arithmetic guarantees nearness, and a plan says which bits.**
  Fortrania chooses what is fused and in what order, routine by
  routine. What a level is held to is nearness: at least as near the
  exact result as strict arithmetic, by the rule above, and within a
  range of what the reference compiler and other compilers give, both
  measured against the exact referee. That is parity in a range, where
  strict arithmetic's is parity in bits. The order a level comes to is
  built in and takes nothing of the machine, so a level gives one
  result on every machine within one version, and a plan kept in a file
  is to give it across versions: [*The planner*](#the-planner). An
  order that follows the machine, the sizes of its caches or the number
  of its cores, is to be asked for. How near is a setting beside the
  switch, [*How near fused arithmetic comes: a level, and an order for
  each
  sum*](#how-near-fused-arithmetic-comes-a-level-and-an-order-for-each-sum).
- **Fused takes in every kind of joining that changes bits**: a product
  and a sum in one rounding; a sum taken in several parts; work joined
  across statements or routines where the joining changes an order.
  Joining that keeps every element's order, loops run as one, a product
  used as it is made, changes no bit and is strict arithmetic's, with
  no switch. One switch is enough because a program chooses the
  guarantee and nothing below it: which kinds are fused is Fortrania's,
  written in each routine's design, and no switch for each kind is
  planned. The setting of the fallback above, two roundings where the
  processor has no instruction, is the one other, and comes later.
- **The switch is `FORTRANIA_EnableFusedArithmetic`**, in the manner of
  the platform's `DOTNET_EnableHWIntrinsic`. A process reads it once: the
  application's own setting, `Fortrania.EnableFusedArithmetic` in its
  `runtimeconfig.json`, which a project file writes with a
  `RuntimeHostConfigurationOption` item, and the environment variable
  where that is unset; `1` or `true` to fuse, `0` or `false` not to.
  Unset, strict arithmetic, until fused arithmetic becomes the default
  and `0` is the way back. The variable's name is spelled exactly, since
  Linux and FreeBSD tell its cases apart. It is declared a feature
  switch, `FeatureSwitchDefinition`, so that a trimmed or ahead-of-time
  build can fix it and leave the other arithmetic out. A change after the
  first read does nothing, so a process never mixes the two. Not "kernel
  fusion": elsewhere that is the joining of kernels into one pass.
- **The switch costs nothing in a loop, measured, with two rules.** The
  platform's compiler, given a field read once and kept `readonly`, in a
  helper written in line in a tight loop, left no check in the code it
  recompiled with full optimization: a product and a sum, `vmulsd` and
  `vaddsd`, with the switch off, and one `vfmadd213sd` with it on. A
  method marked to be compiled for speed at its first call, and compiled
  before the field was read, kept the check in the loop, on every
  element. So generated code is never so marked, and goes the way that
  leaves no check; and a routine of the kernel reads the switch once, as
  it is entered, and calls the routine of the arithmetic chosen, whose loops
  never see it. A build ahead of time keeps the check in generated code
  unless the switch is fixed when it is built.
- **The backend is the platform's, and a host may narrow it.** `Simd`
  by default, in the widest vectors the processor has, 512, 256 or 128
  bits, then single elements; and `Scalar`, one element at a time,
  where it has none. `FORTRANIA_KernelMaxVectorBitWidth`, or a
  context's own setting, holds the kernel to narrower vectors or to
  none, and the platform's `DOTNET_EnableHWIntrinsic=0` a whole process
  to none; either runs the scalar backend, which is how a result is
  diagnosed. It changes speed and never a bit:
  [`docs/design/optimization.md`, *The kernel takes vectors of 512 bits
  where the processor has
  them*](../design/optimization.md#the-kernel-takes-vectors-of-512-bits-where-the-processor-has-them).
- **The translation offers both kinds of arithmetic, and the process
  chooses.** Where
  the generated code itself is fused, the translator writes what allows
  either: a helper of the runtime for one operation, which the
  platform's compiler writes in line, as measured above; and a loop
  whose order changes written twice, with one check before it. A
  setting of the translation may write strict arithmetic's alone, which
  is smaller.

### In the runtime: backends as classes, arithmetic as a type

Each routine of the kernel has one body for each backend, and the
arithmetic is a type parameter, a structure the platform's compiler
builds the body for once for each arithmetic, so that one loop serves
both. Built, with the product of matrices:
[`docs/design/optimization.md`, *The kernel's routines give the
textbook's bits by default, as fast as that
allows*](../design/optimization.md#the-kernels-routines-give-the-textbooks-bits-by-default-as-fast-as-that-allows).
Left:

- **`Fortran.MultiplyAdd ( a, b, c )`, one operation of generated
  code**, by the same two structures, which the platform's compiler
  writes in line. Measured on one loop with the arithmetic as a type:
  `double` under the strict structure gave `vmulpd` and `vaddpd`, under
  the fused one `vfmadd213pd`, and `int` under the fused one `vpmulld`
  and `vpaddd`, integers having nothing to fuse; no call and no check
  was left. The platform's own routines over spans are built the same
  way, an operator as a structure given to one loop.
- **Where fused arithmetic's order follows the machine**, each
  configuration it can take, a length of part or a number of sums under
  way, is to have a scalar definition of its own order, which the tests
  hold that configuration's bytes to.
- **The names.** `Simd` is what the processors' makers, the compilers
  and the platform's documents call work on many elements by one
  instruction. Not "vectorized", since in Fortran a vector is an array of
  one dimension, as in "a vector given first"; not "tensor", which in
  the platform's routines over spans names the data and not the
  technique, and on a graphics processor names its units for products
  of matrices; not "accelerated", which elsewhere means a device beside
  the processor. `Scalar` and not "plain", since scalar against SIMD is
  the pair the processors' makers use, and a scalar in Fortran is a
  single value, which is what it works on; and it is a backend, not an
  arithmetic, since fused arithmetic has a scalar backend too, its
  definition. The arithmetic that keeps the textbook's bits is strict,
  as Java's `strictfp` is, every operation rounded as IEEE
  754 has it in the order written, and as the strict models of Intel's
  and Microsoft's compilers are, which promise the flags of floating-point
  exceptions and modes of rounding besides, as this does not. Not
  "standard": here that is the standard of the language, which lets a
  compiler take a sum in any order that is the same in mathematics, the
  very freedom strict arithmetic refuses. Not "tier" for the two kinds of
  arithmetic, which reads as a rank and is also the name of the
  platform compiler's levels of compiling, which the switch's costs
  above are about; and not "path" for the backends, which in a runtime
  of files is a file's. The words are in
  [`GLOSSARY.md`](../../GLOSSARY.md).

### A device beside the processor, far off

A graphics processor would be another backend, and would keep both
kinds of arithmetic as they are. Not planned beyond what follows.

- **One contract, many devices.** The interfaces differ too much to be
  one backend: CUDA, HIP, Metal, Vulkan, OpenCL, DirectX and SYCL, each
  with its own language, platforms and defaults. What is one is the
  contract: a routine's parameters, each arithmetic's guarantee, and the
  tests against `Scalar` under each. The basic linear algebra routines are the
  precedent: one interface, and the reference routines, OpenBLAS, MKL and
  cuBLAS behind it.
- **Each device a package of its own**, named for what it uses, `Cuda`
  first if any, which an application takes in and registers on a
  context, as it gives a context its files and its heap; nothing of it
  in the runtime. Generated code holds its context already, and gives it
  to a routine of the kernel as one more argument. The arithmetic is the
  process's, a constant inside every loop; the device is the context's,
  asked once for each call, so it can be an object, and two contexts
  can have two devices, or none.
- **The backend is chosen call by call**: the device, where one is
  registered, takes the routine, its type and its arithmetic, the work is
  large enough to pay for copying to it and back, with a size for each
  routine on each device, and the device is well; else `Simd` where the
  platform has vectors; else `Scalar`. Under strict arithmetic every
  backend gives its bits, so falling back changes only speed, a device
  out of memory or its driver failing included, and a device that
  cannot give them for a routine declines it, and never gives something
  near them. Under fused arithmetic a device takes an order of its own,
  held to the same nearness as the processor's.
- **What makes a device pay is data kept on it** between calls, which
  is a heap's whose memory lives on the device: [`memory.md`, *A
  context's native memory comes from one
  heap*](memory.md#a-contexts-native-memory-comes-from-one-heap).
- **The textbook's bits are there to be had.** A thread for each element
  of a product, adding its products in order, is many results at once,
  which keeps the bits, and is what such a processor does best. What is
  to be turned off is its compilers' defaults: CUDA joins a product and
  a sum in one rounding unless told not to, and its options for speed
  take small numbers of single precision as zero.
- **What it would gain is unmeasured.** The libraries translated work in
  double precision, which the graphics processors of an ordinary machine
  run at a thirty-second to a sixty-fourth of their speed in single, and
  those made for data centres at full speed.

## What was measured

One program of twenty tests, each of one thing an optimizer may change,
built by the reference compiler, gfortran 16.2 on Windows x64, at nine
settings, and by the second, ifx 2026.2, at nine; and translated. Each
was set against the reference compiler without optimization, element
for element over a thousand values. *same* is the same bits, and
*other* is not.

| Test | gfortran `-O1`, `-O2` | `-O3` | `-march=native` | `-Ofast` | ifx, its default | ifx `/fp:precise` | ifx `/QxHost` | Translation |
|---|---|---|---|---|---|---|---|---|
| `X*Y+Z` in a loop | same | same | other | same | same | same | other | same |
| A sum in a loop | same | same | same | other | other | same | same | same |
| `SUM` | same | same | same | other | other | same | other | same |
| `DOT_PRODUCT` | same | same | same | other | other | same | same | same |
| Division by a value the loop does not change | same | same | same | other | other | same | other | same |
| `SQRT` | same | same | same | same | same | same | same | same |
| `EXP`, `LOG`, `SIN`, `COS`, `ATAN2` | same | same | same | same | other | other | other | same |
| A real to a whole power known as it runs | same | same | same | same | same | same | same | same |
| A real to a real power | same | same | same | other | other | other | other | same |
| A power of named constants | same | same | same | same | same | same | same | other |
| Numbers too small for the type | same | same | same | other | other | same | other | same |
| A complex quotient with large parts | same | same | same | other | same | same | same | same |
| `(X + BIG) - BIG` | same | same | same | other | other | same | other | same |
| The sign of a negative zero; a not-a-number unequal to itself | same | same | same | other | other | other | other | same |
| `MAX` and `MIN` given a not-a-number | other | other | other | same | other | other | other | same |
| An impure function, in `.AND.` and twice in a sum | other | other | other | other | same | same | same | other |
| Two arguments that are one array | same | other | other | other | other | other | other | same |
| `MATMUL` of a 40 by 50 and a 50 by 30 | same | same | same | same | other | other | other | other |

What the columns hide: fused products come with a processor that has the
instruction, `-march=native` or `/QxHost`, and not with the plain target
the compilers choose by themselves, nor with `/fp:precise`. ifx at `/Od`
and `/fp:strict` raises a real to a whole power otherwise than gfortran,
and at `/fp:consistent` works out a power of named constants otherwise.
The product of matrices is the library's in both gfortran columns, being
larger than it writes in line.

## Closing the gap to the reference compiler's library

Measured after fused `MATMUL` was built, on the machine of
[`docs/design/optimization.md`](../design/optimization.md): one core of
an Intel processor of the Cascade Lake generation, a product of 1,024 by
1,024 in double precision, vectors of 512 bits, the programs run in
turn, five rounds.

- **What the reference compiler's library does, from its source**, read
  for the facts and not copied: its `MATMUL` is a translation into C of
  a blocked product of matrices published on netlib, "Superscalar
  GEMM-based level 3 BLAS". It takes the product's columns 512 at a
  time, the shared dimension 256 at a time and the rows 256 at a time;
  copies each block of the first matrix, 256 rows by 256, into a buffer
  taken from the heap before working on it; and keeps a tile of 4 by 4
  elements of the product in sixteen sums. It is compiled with
  `-ffast-math`, which lets its compiler take those sums in another
  order, and once for each of several kinds of processor, plain, AVX,
  AVX2 with fused operations, AVX-512 and two of AMD's, of which it
  takes the first the processor has when the program first calls it.
  So its order is its compiler's and its processor's, and its fast
  arithmetic promises nothing of a not-a-number, an infinity or the sign
  of a zero.
- **Its order, found by its results**: on this machine each element's
  products are taken in parts of 256; each part in eight sums under way
  at once, the k-th product into the sum k modulo 8, a product and a sum
  in one rounding; the eight then added by halves; and each part's sum
  added to those before it. That order gave its bits for 200 elements of
  200, and with two roundings for 46. Eight is what a vector of 512 bits
  holds, so another processor's would likely differ.
- **What its compiler does with the program's own loops**, measured: at
  `-O2` it takes loops of one element at a time many at once, in
  vectors of 128 bits for a processor of no particular kind; with
  `-march=native` on this processor in vectors of 256 bits, not 512,
  which it prefers on Intel's processors unless told otherwise; and it
  takes a sum in its order, its products many at once and its additions
  one after another, unless `-ffast-math` lets it do otherwise, and then
  the order follows the width of the vectors.
- **The platform's compiler gives a routine all 32 registers of
  AVX-512 only if the routine calls nothing.** In a method that makes
  any call, values kept through a loop were held in the ten registers a
  call must keep on Windows, `zmm6` to `zmm15`, and the rest on the
  stack, loaded and stored at every turn; in one that calls nothing, 28
  sums stayed in registers and none went to the stack. So the
  innermost routines call nothing. Linux, where a call keeps no
  register of vectors, is to be measured.
- **One core's fused operations of 512 bits came to about 52 GFLOP/s
  with 24 sums under way or more**, and to about 24 with 8 to 20. Their
  latency and the two units that do them would have eight enough; this
  processor wanted 24. The reference compiler's library comes to about a
  third of it.
- **The length of the parts**, against the reference compiler's order,
  by the exact referee: parts of 64 are one part on a short sum, and
  were no nearer than strict there, where the library's eight sums
  under way made it twice as near; parts of 16 in blocks of 256 came as
  near as the library at every length tried, and nearer from 1,000
  products on. A part as long as a larger block for the cache was the
  slowest, so that letting the part follow the cache gained nothing.
  What came of it is the levels, below.

## Set against two libraries of linear algebra

Measured for the levels of the next part, on the same machine and one
core: Intel's MKL, set to one thread; BLIS, built from its source for
this kind of processor without threads, its `skx` configuration; and
libgfortran, the library of gfortran, the reference compiler, whose
`MATMUL` the part above describes. MKL was
measured by its results and its time alone, and not read.

- **Every routine was called from one process, in turn.** The machine's
  speed changed up to twofold from one minute to the next, and the same
  code run as two programs came out forty parts in a hundred apart. So
  the libraries, libgfortran among them, were loaded into
  the process of a prototype of the kernel; each round called every one
  once, in an order that turned; and what is given is the middle of the
  rounds' ratios to one routine, over fifteen rounds. Ratios so measured
  held to about one part in twenty in a race, and to about eight in a
  hundred from one race to another. Times are not given.
- **What each does with a sum, found by its results**, every element of
  a product of 64 by 64 having their bits:
  - BLIS takes each element's products in blocks of 256 of the shared
    dimension, a block in one sum, a product and a sum in one rounding,
    and adds each block's sum to those before it.
  - MKL does the same with blocks of at most 384, the sum divided into
    as few as that allows and evenly, the first taking what is left
    over: 1,024 products as 342, 341 and 341.

  Neither splits a block, so neither comes nearer than the length of a
  block allows, and neither chooses by accuracy. Each is a check of the
  kernel's own orders from outside, bit for bit.
- **What BLIS's source has for this processor**: a tile of 16 rows by 14
  columns in 28 registers, two vectors of rows against fourteen values
  of the second matrix, each spread over a register; the loop over the
  shared dimension written out four steps at a time; the tile of the
  product asked for from memory before it is needed; blocks of 256 of
  the shared dimension, which may grow to 320 to take in a short
  remainder, and of 240 rows. The sizes are those its authors' model
  gives for this processor's caches: a block of the first matrix is half
  of the second cache, and a panel of the second matrix most of the
  first.
- **How near each came** is in [`docs/design/optimization.md`, *Where
  the kernel stands beside compilers and
  libraries*](../design/optimization.md#where-the-kernel-stands-beside-compilers-and-libraries),
  up to 4,096 products. Beyond it, at 16,384 products of values from 0
  to 1: strict left a mean error of 2.6e-15, MKL, BLIS and libgfortran
  1.5e-16 to 1.6e-16, and the levels 4.4e-17 to 4.8e-17; without
  compensation `Normal` and `Higher` came to 1.6e-16 there, the blocks
  added one after another being what is left of the error. On sums
  that cancel to a thousand-millionth of their size, only `Highest`
  kept its digits.

- **libgfortran is nearest of the others on short
  sums, by its vectors**: its eight sums under way are the eight values
  of a vector, so that a sum of 32 products is four steps long and
  folded in three. The kernel's vectors hold eight elements of the
  product, a sum each, and it shortens a sum by taking it in parts
  instead. Below 32 products the library's advantage was gone: 1.1e-16
  at 24.
- **What made the prototype faster is built**, a tile of 2 vectors of
  rows by 14 columns with blocks of 256 of the shared dimension, a
  block's last part added to the product from the registers, a small
  first matrix read where it lies, and buffers kept from one call to
  the next, which was the most of the gain: [`docs/design/optimization.md`,
  *A fused product takes each sum in the order its level
  names*](../design/optimization.md#a-fused-product-takes-each-sum-in-the-order-its-level-names).
  Left of it: **the second matrix packed eight steps of eight columns
  at once**, turned in the registers, which gained up to 7 parts in a
  hundred.
- **What gained nothing on this processor**: the loop over the shared
  dimension written out four or eight steps at a time; asking memory for
  the product's tile or the first matrix ahead of need, in four ways
  tried, of which one cost two fifths; stores that pass the caches by,
  which cost 6 to 31 parts in a hundred; and a tile of 2 by 7 with a
  second set of sums in the registers. The platform's compiler had
  written the innermost loop as BLIS's is written by hand, 28 sums in
  registers and none on the stack, and this processor runs far enough
  ahead of itself to do the rest. BLIS writes its loops out by the
  processor: four steps for most, 32 for one of narrow cores. So these
  are kept as choices of a plan, for processors that want them.
- **What changes no bit**, each checked bit for bit over products with
  ragged edges: the tile, the heights of the blocks of rows and columns,
  writing the loop out, asking memory ahead, packing in either way or
  reading in place, and which buffers are used. What changes bits is
  the order alone: the length of a part, how parts are gathered, the
  depth of a block, and compensation.
- **MKL's lead that is left** is a sixth to three tenths on large
  products through the whole pipeline, more on those of few terms, and
  not explained; it is measured from outside only.

## How near fused arithmetic comes: a level, and an order for each sum

Fused arithmetic promises nearness, and a program may ask for more of
it. Decided: the levels, their names, and that a level is a floor.
Built: the setting, of the process and of a context, the order as a
value, and the product of matrices in every order below, with the
blocks' compensation, [`docs/design/optimization.md`, *A fused product takes
each sum in the order its level
names*](../design/optimization.md#a-fused-product-takes-each-sum-in-the-order-its-level-names).

- **The setting is `FORTRANIA_FusedArithmeticAccuracy`**, or
  `Fortrania.FusedArithmeticAccuracy` in the application's settings,
  read once by the process, as PyTorch's
  `set_float32_matmul_precision` is one setting of a process. Its values
  are `Normal`, `High`, `Higher`, the default, and `Highest`, read by
  name; their numbers, -2 to 1 with the default at zero, keep the order
  for a comparison and are not a program's to write. It applies to every
  operation of fused arithmetic that chooses an order, does nothing
  under strict arithmetic, and never changes a type or takes an
  approximate function. A routine of the kernel takes its context's
  level, where a host gives a context one for a part of its work; an
  operation of generated code keeps the process's.
- **There is no level below `Normal`.** One sum for each block, as the
  two libraries above take it, costs the same as `Normal` and is
  further.
- **A level is a floor.** The planner gives at least the nearness the
  level names, and more where more costs nothing: shorter parts on a
  product of few terms, whose time is the writing of the product. Three
  rules hold it:
  - **The choice is worked out, never timed**: from the level, the
    lengths and the plan, so that one input gives one result run after
    run.
  - **It comes from a model of cost**, the measurements above turned
    into rules.
  - **The tests hold the floor**, by the exact referee, and not which
    order was taken above it.
- **The order of a sum is a value, `SummationOrder`**, of five numbers:
  its kind, the length of a part, the length of a group of parts, the
  depth of a block, and from how many blocks the adding of blocks is
  compensated. It is written as a short code, and read back from one,
  for a test, a log, and later a setting:

| Code | The order |
|---|---|
| `P128` | Parts of 128 products, each one sum, added one after another |
| `T16-64` | Tiers: parts of 16 added one after another into a group of 64, and the groups likewise; a third length would gather the groups |
| `C8` | A cascade: parts of 8 folded in pairs as a counter in binary carries, so that a block's parts make a tree |
| `D2` | Every product and every addition with its error kept and added at the end, Ogita, Rump and Oishi's Dot2 |
| `S8` | Stripes: eight sums under way along the sum, folded by halves, which is libgfortran's order on the machine measured on |

After the kind come the depth of a block and the compensation:
`T16-64.k256.c8` is tiers of 16 and 64 in blocks of 256, compensated
from eight blocks; the block is a tier above them, so that a third
length has room only in deeper blocks. The tiers' sums are kept in
memory and not in registers, so their number is not the processor's
to limit; the cascade is where a tier for every doubling leads. BLIS above is `P256.k256`, and MKL `P384` divided
evenly. What only speed follows is to be written after an `@`:
`T16-64.k256.c8 @ 2x14`, the tile in vectors of rows by columns. The
depth is what BLIS calls KC, and the tile its MR by NR.

- **Compensation is of the blocks**: each block's sum is added to the
  product with the addition's own rounding error worked out, Knuth's
  TwoSum, and kept in a matrix beside the product, which is added at
  the end. It makes the error of a long sum level, and costs memory and
  not arithmetic: a tenth more time with blocks of 256, and four tenths
  with blocks of 128, which is why the blocks are of 256. It is taken
  from eight blocks on; below that the blocks' additions are too few to
  matter.
- **What each level runs**, as built, with the time and the nearness
  the prototype measured:

| Level | Order | Time against Normal | How near |
|---|---|---|---|
| `Normal` | `P128.k256.c8`; `P16` where it costs nothing is not built | 1 | Nearer than both libraries of linear algebra, by up to three times |
| `High` | `T16-64.k256.c8`, and parts of 8 for sums of up to 64 | 1.1 to 1.15 | About libgfortran, and nearer from 128 products on |
| `Higher` | `C8.k256.c8` | 1.3 to 1.55 | Nearer than libgfortran, but for a tie at sums of 32 to 48 |
| `Highest` | `D2` | 8 to 11, which is its arithmetic's cost: eleven operations where `Normal` has one | Every digit, on sums that cancel too |
| The first three, for a matrix of up to 128 rows by a vector, sums of 8 to 128 products | `S8` | 0.45 to 0.7 | As `Higher` |

A level is a floor, so where one order is both nearer than a level asks
and faster than its own, every level below takes it: `S8` is the first,
built, `docs/design/optimization.md`. More such are looked for where a
product waits on its arithmetic and not on memory, which is where an
order can be both.

Every level but `Highest` was faster than libgfortran. Tiers of 8 and 64
came within a twentieth to a tenth of
the cascade's error at 1.2 to 1.3 times Normal's time, and nearer with
compensation; it may yet take `Higher`'s place. A cascade of parts of
4 matched libgfortran at 32 products and cost a
seventh more than parts of 8 for a twenty-fifth less error: left out.

- **The best part is as long as the square root of what it divides**: a
  sum's error grows with the length of a part and with how many parts
  are added one after another, and the two are equal there. In blocks of
  256 that is 16, at every length of sum, since the blocks are added
  apart; and 8 for a sum shorter than a block of 64.
- **The order follows the level and the product's shape, and nothing of
  the machine.** Tiles, blocks of rows and threads change no bit, and
  an element's sum is taken in one place of a vector whatever the
  vector's width. So one rule, a function of the level and the sizes
  alone, serves the runtime and is to serve the translator, where a
  size is a constant. It asks two things: that the depth of a block
  belongs to the level and not to the caches, which a tile's width can
  make up for; and that threads divide rows and columns, or divide a
  sum only into blocks gathered in an order fixed beforehand. Held on
  processors of four makers, under three operating systems and in both
  byte orders: [`docs/design/optimization.md`, *Made fast on one
  machine, and one result on every machine
  tried*](../design/optimization.md#made-fast-on-one-machine-and-one-result-on-every-machine-tried).
  What is promised of it is in [*The planner*](#the-planner).
- **What nearness does not settle holds at every level.** A sum that is
  an infinity or not a number is given as it is, and no error is added
  to it: without that, `D2` and compensation make a not-a-number of an
  infinity. Each level is tested on such values, and on sums that
  cancel.

## The planner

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

- **A plan has two parts, and only one of them changes bits.** The
  order of a sum, `SummationOrder`, follows the level and the lengths
  and nothing of the machine: [*How near fused arithmetic comes: a
  level, and an order for each
  sum*](#how-near-fused-arithmetic-comes-a-level-and-an-order-for-each-sum).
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
      one the count of units for fused operations of 512 bits goes by
      the tier in its name, which one pattern takes.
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
  measurements above came to of themselves.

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
- **A context's plan is to be saved to a file, and taken from one.**
  Booked, and not built. For a result that is to be the same wherever
  it is worked out: on another machine, or in every process and on
  every machine that share one piece of work, each given the file one
  of them wrote. What a context saves is static: what it resolved.
  - **The file holds what was decided, and never the setting it was
    decided from.** A context set to `Normal` writes the orders
    `Normal` came to there, by their codes, and for which lengths of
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
      many threads share it, the cores and the threads of each. A part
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

## The plans, by what is changed

### Arithmetic

- **A product and a sum in one rounding.** Both compilers do it only
  where they target a processor that has the instruction, and never
  without optimization. The translation never does, and the platform's
  compiler does not on its own. Fused arithmetic does it, for `MATMUL`
  so far, and faster; nearer only with the sum in parts besides.
- **Division by a value that does not change, as a product by its
  reciprocal.** `-Ofast`, and ifx by default. Not the same bits, and
  not nearer: the reciprocal is rounded as it is kept, however many
  digits it was worked out with, and the product is rounded again. Not
  planned as it stands, in either arithmetic.
- **The same with the remainder put back, a candidate for fused
  arithmetic.** The quotient from the reciprocal; its remainder, the
  dividend less the quotient times the divisor, which a product and a
  sum in one rounding gives exactly; and the remainder times the
  reciprocal added: Markstein's division, three operations of the kind
  of a product for one division, which this processor does some thirty
  times more slowly. It gives the rounded quotient nearly always, and
  not provably always, so it is never strict arithmetic's. Only for a
  divisor well within the type's range, asked once before the loop: the
  reciprocal of a very small one overflows, and of a very large one
  loses its digits. Written as the fused product and sum are, a helper
  of the runtime that the process's switch chooses in, the translator
  proving only that the divisor does not change. To be measured against
  the exact referee, how often it differs from the division and by how
  much, where loops of divisions are met: the triangular solves first,
  whose libraries divide by a reciprocal of the diagonal uncorrected.
- **Numbers too small for the type, flushed to zero.** `-Ofast`, and ifx
  by default at `/O2`. A program that meets them is told something
  false: never done.
- **Parentheses taken away, `(X + BIG) - BIG` as `X`.** `-Ofast`, and ifx
  by default, which `/Qprotect-parens` stops. The language has
  parentheses kept: never done.
- **Assuming no value is ever a not-a-number or a negative zero.**
  `-Ofast`, and ifx's `SIGN` by default, which `/assume:minus0` stops.
  Never done.
- **A complex quotient with no scaling.** `-Ofast` overflows where the
  parts are large, as `/Ofast` does. The translation scales, as the
  reference compiler does in line: kept.

### Sums and their order

- **A sum taken in several parts at once.** `-Ofast`, and ifx by
  default, in a loop, in `SUM` and in `DOT_PRODUCT`. Strict arithmetic
  keeps the order; fused arithmetic takes a sum in parts, of a length it
  chooses by a level. Built for `MATMUL`, in the order its level names,
  where fusing alone came no nearer:
  [`docs/design/optimization.md`](../design/optimization.md). `SUM` and
  `DOT_PRODUCT` are to take the same orders.
- **A sum over the images of a coarray**, `CO_SUM` and the like, from
  Fortran 2008. MPI's sum over processes, which OpenCoarrays takes it
  by, leaves the order to the library, so a result may change with how
  many processes there are. Strict arithmetic is to add the images'
  values in the images' order, whatever carries them; fused arithmetic in
  a shape of Fortrania's choosing, a tree say, and the same shape on
  every transport. Otherwise a transport would change bits, which no
  backend may. With the coarrays, in [`ROADMAP.md`](../../ROADMAP.md).
- **Many elements at once, each worked out alone.** Both compilers at
  `-O2` and above; it changes no bits, and strict arithmetic is to do
  it wherever a measurement shows it pays.
- **`MATMUL`.** The reference compiler's library takes several sums at
  once, in an order it picks for the processor as the program runs, and
  writes the product in line, in the definition's order, only where it is
  small or `-finline-matmul-limit` asks; three forms with `TRANSPOSE` it
  never writes in line: [`VARIANCES.md`, *Where a result is one of
  several*](../../VARIANCES.md#where-a-result-is-one-of-several). ifx has
  its own order, and `/Qopt-matmul` hands the product to a library of
  linear algebra. Built, in both kinds of arithmetic: blocked for the
  caches, packed where large and over many elements at once, with the
  definition's order kept in each element under strict arithmetic and
  a level's order under fused, which the lowering calls for arrays
  whose rows lie together,
  [`docs/design/optimization.md`](../design/optimization.md). Planned:
  the planner's sizes for other processors, threads, and the same
  routines for the products of matrices in the libraries translated.

### Functions of the language

- **The mathematical library.** gfortran calls the system's, and so does
  the translation; ifx has its own, which differs in the last bit at
  every setting tried. Kept: [`VARIANCES.md`, *Where a result is one of
  several*](../../VARIANCES.md#where-a-result-is-one-of-several), has the
  systems measured.
- **A power of named constants worked out when compiling.** Both
  compilers do it at every setting, with as many bits as it takes and
  rounded once: `1.0000001 ** ( 2 ** 27 )` is 8,886,102, and the
  same power taken by squaring as the program runs is 8,850,397. The
  translation takes it as the program runs. Planned, for strict
  arithmetic: a constant expression worked out as the reference compiler works
  it out, which is a fault mended and not a speed gained.
- **A real to a whole power** is taken by squaring in both, and in the
  translation, to the same bits; but ifx at `/Od` takes it otherwise.
- **`MAX` and `MIN` given a not-a-number.** The reference compiler gives
  the not-a-number without optimization and the other argument with
  it; ifx gives the second argument. The translation gives the
  not-a-number, as the reference compiler without optimization: kept.

### What a program can tell apart

- **An operand of `.AND.` or `.OR.` that is not needed.** The language
  lets a compiler leave it unevaluated. The reference compiler evaluates
  both without optimization and not with it; ifx evaluates both always;
  the translation leaves the second, which an impure function there
  shows: [`logical-operand-not-evaluated`](../../VARIANCES.md#logical-operand-not-evaluated).
  A candidate for a setting, as every row there is.
- **A function called twice with the same arguments, called once.**
  gfortran does it for a `PURE` function with optimization, and for any
  with `-faggressive-function-elimination`; ifx did not in the test. The
  translation calls it twice: kept.
- **Two arguments that are one array.** FORTRAN lets a compiler assume
  that a procedure's arguments do not overlap where one is stored to,
  and gfortran at `-O3`, or at `-O2` for a processor with wider
  registers, and ifx at every setting but `/Od` and `/fp:strict`, then
  gives another result for a program that breaks the
  rule. The translation does what the program says in the order it says
  it. A setting that lets strict arithmetic assume it, and work over
  many elements at once where it could not otherwise, is a candidate;
  not planned yet.
- **Local variables kept from one call to the next, or set to zero.**
  `-fno-automatic`, `-finit-local-zero`, ifx `/Qsave` and `/Qzero`. A
  program that reads a local it did not set in the same call, as one of
  a public collection of programs tried so far does, works with one and
  not the other. Candidates for settings, for programs that need them.

### Across routines

- **Inlining one routine into another.** Both compilers at `-O2` and
  above, gfortran's link-time optimization and ifx's `/Qipo` across
  files. The platform's compiler inlines small methods as it compiles;
  nothing is planned beyond it.
- **Seeing a routine for what it is.** A translation of a library of
  linear algebra may say that a routine of it is the product of
  matrices, and have it call the kernel's, as the kernel's plan has it.
  After the kernel, by priority.

## Many elements at once: the patterns

**Many results at once keep their bits; the terms of one result at once
do not.** An element worked out alone is the same whichever others are
worked out beside it, so whatever is element by element, whatever moves
values and does not compute them, and whatever computes exactly, is
strict arithmetic's. Only a sum or a product of reals over many elements,
whose order is its rounding, is fused arithmetic's; and an element's
product and sum, which fused arithmetic may join into one rounding. What
a translated program does over many elements, pattern by pattern, with
what each arithmetic takes of it and what is built, is a table of
[`FEATURES.md`, *Optimization*](../../FEATURES.md#optimization), which
changes as each is built.

- **Not planned:** mathematical functions over many elements at once,
  which would keep the bits only were the single ones ours too, and
  they are the system's, as the reference compiler's are; and
  `RANDOM_NUMBER`, whose generator is one stream, a value after
  another. Only turning its integers into reals could be done many at
  once; jumping ahead in the stream, which the generator allows, could
  split it, and is for later.
- **`MAXVAL` given a not-a-number** is to be settled when it is built:
  the reference compiler passes over it and gives the largest of the
  rest, and the platform's routines over spans give the not-a-number.
  Which is the better answer is a question of what a program means by
  it, and not of accuracy.
- **The platform's routines over spans**, `System.Numerics.Tensors`,
  are a package of their own, not of the platform's framework. Where
  they are drawn on, two of them want care: their sum takes the
  elements in another order, so it is fused arithmetic's at most; and
  their largest gives a not-a-number where any element is one. The
  kernel's plan has it that the kernel is ours, and draws on them,
  attributed, where that helps.

## Measurements still to make

- **The reference build at `-O3`** for the comparison of the libraries
  translated, with `-ffp-contract=off` as at `-O2`. On the test above it
  changed no bits but those of the arguments that overlap, which is what
  the comparison at `-O2` is there for, more strongly. To be measured on
  the libraries before it replaces or joins `-O2`.
- **The same tests on Linux and FreeBSD**, where the compilers target
  other processors by default and the systems' libraries differ.
- **The sizes of the blocks for other processors**: 128, 512 and 4,096
  were measured on one; the planner is to work them out from the caches.
  Where packing starts, by kind of vector, likewise.
- **The registers on Linux**, where a call keeps no register of
  vectors, so that a value kept through a call would always go to the
  stack.
- **Sums of 32 to 48 products**, where libgfortran is as near as any
  order of the kernel's short of `D2`, or nearer:
  6.1e-17 at 32 against the cascade's 6.3e-17. Its eight sums under way
  cost it nothing there, and a part of four steps costs the kernel a
  seventh of its time. A challenge left open.
- **`Highest` in a packed tile**: tried at 4 to 7 times `Normal`'s time
  where the loops built take 8 to 11, but against a `Normal` slower
  than the one built since; to be measured again.
- **The levels' speed on other processors.** That a level gives one
  result on all of them is held, `docs/design/optimization.md`; how
  fast it is was measured on one.
- **The tile of 128 bits on a processor of Arm64**, which has 32
  registers where one of x64 without vectors of 512 bits has 16: the
  tile there is the one measured for 256 bits, and may want to be
  larger.
- **Vectors of 256 bits against a library held to them.** The race so
  far sets the kernel held to 256 bits beside libraries that take 512,
  which says nothing of a processor that has no more than 256.
- **Larger tiles for products of 16 to 24 a side.** OpenBLAS, built for
  the processor measured on, has routines for small matrices, taken up
  to a hundred cubed products, whose tiles are of up to four vectors of
  rows by four or six columns over the matrices where they lie, where
  the kernel's are of two by four, and the very small products' loops
  of one by four. It is what leaves the kernel at twice OpenBLAS's time
  from 16 by 16 by 16 to 24 by 24 by 24. Two vectors of rows in those
  loops, tried, gained little and cost the smaller products as much:
  what the platform's compiler makes of the wider loop is to be read
  before another try. Of what else its source showed, the rows under a
  mask are built, and its vectors along the shared dimension where the
  rows are few are the lanes, below.
- **The loops that are no micro-kernel, by width**: those of the strict
  tiles, of `Highest` and of the pass that adds a block with its errors
  are in vectors of 512 bits and then in the platform's own, and are to
  be written for each width as the micro-kernels and the small
  products' loops are.
- **Vectors of 64 bits**, an idea kept for the pleasure of it: Arm has
  them, as the first processors of x86 with vectors did, and they hold
  one value of double precision, which is no vector, or two of single.
  Nothing is expected of it.
- **Stores under a mask on processors of AMD.** Some of them are slow
  at such a store in vectors of 256 bits, and the rows of a very small
  product that fill no vector are stored so wherever the processor has
  the instruction. Measured on one of Intel's alone; to be measured
  there, and the rows taken one element at a time on a processor where
  that is the faster.
- **Lanes for a tall matrix by a vector.** `S8` is taken up to 128 rows:
  taller, its eight columns read at once wait on memory. Two or three
  vectors of rows at a time, or a block of rows with its lanes kept in
  memory and the columns read down, may carry it further.
- **Lanes along the sum, for a vector by a matrix.** Tried, with the
  same bits as along the rows: 0.38 of `Normal`'s time at 1 row by 16
  columns by 32 products, where along the rows took 1.4. To be written
  for each width, eight lanes being one vector of 512 bits, two of 256
  or four of 128.
- **Lanes for every product whose sums are short.** Along the rows a
  product of four rows by four columns and more took 1.8 to 3.8 times
  `Normal`'s time in a first routine of one column at a time; with
  tiles of several columns it may come near enough to be every level's
  order for short sums, and then also what a plan that chooses by
  length alone would take.
- **`Normal`'s parts on a product of one column.** They keep one sum
  under way for each vector of rows there, and three spare ones worked
  out and not stored: four vectors of rows at a time would use them.
  Where the lanes are not taken, a tall matrix by a vector or sums of
  more than 128 products.
- **The lanes against the strict tiles, a matrix by a vector.** In the
  snapshot of 2026-12-20 the fused levels took twice the strict
  routine's time at 64 rows by 64 products, through the whole pipeline;
  the routines alone, in turn in one process, 1.25 to 1.5 times at 32
  to 128 rows, and 0.6 at 16 rows by 16. The strict tile takes two
  vectors of rows at once and spreads each value of the vector once for
  both; the lanes take one vector of rows, and spread each value again
  for every one. Two vectors of rows at a time, sixteen sums, would
  share them, where the processor has the registers. Why the
  pipeline shows more than the routines do is not known.
- **A wide product of short sums, where MKL leads most.** At 1,024 by
  1,020 by 32 the levels took 0.34 to 0.42 of the reference compiler's
  time in the same snapshot and oneMKL 0.21; the prototype was a tenth
  to a fifth behind there, and nothing tried explained it.
