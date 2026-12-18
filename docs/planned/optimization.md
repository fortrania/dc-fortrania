# Optimization: what is planned

What compilers do to make a program faster, set against what the
translation does, and what is to be done of each. One of the parts of what
is planned, which [`PLANNED.md`](../../PLANNED.md) lists. What is built of it,
the kernel's first routine, is in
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
- **Fused arithmetic guarantees no bits.** Fortrania chooses what is
  fused and in what order, routine by routine, and the choice may
  follow the machine: the width of its vectors, the sizes of its
  caches, the number of its cores. What it is held to is nearness: at
  least as near the exact result as strict arithmetic, by the rule
  above, and within a range of what the reference compiler and other
  compilers give, both measured against the exact referee. That is
  parity in a range, where strict arithmetic's is parity in bits. What
  is aimed at, and not promised: the same bits on one machine under one
  configuration, run after run, so that no sum is split between
  threads.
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
- **The backend is the platform's.** `Simd` by default: vectors of 512
  bits where the platform uses them, then `Vector<T>` of the width it
  chooses, then single elements; and `Scalar`, one element at a time,
  where it has no vectors. The platform's own settings choose:
  `DOTNET_PreferredVectorBitWidth` the width, and
  `DOTNET_EnableHWIntrinsic=0` no vectors at all, which runs the scalar
  backend and is how a result is diagnosed, since under strict
  arithmetic it gives the same bits. Fortrania adds no setting of its
  own for the backend: it changes speed and never a bit.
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
both. Built: the backends, the
interface, both structures, the switch the dispatch reads, and `MATMUL`
in a file of its own, [`docs/design/optimization.md`](../design/optimization.md).
Left: `Fortran.MultiplyAdd`, for generated code.

```text
Fortran.MultiplyMatrices                 public, what generated code calls
FortranKernel.MultiplyMatrices<T>        dispatches: reads the switch once, StrictArithmetic<T> or FusedArithmetic<T>
 |- Simd.MultiplyMatrices<T, TArithmetic>     512 bits, then Vector<T>, then single elements
 `- Scalar.MultiplyMatrices<T, TArithmetic>   one element at a time: the definition
IFortranArithmetic<T>                    a product and a sum, of one value, of Vector<T>, of Vector512<T>
 |- StrictArithmetic<T>                  c + (a * b)
 `- FusedArithmetic<T>                   FusedMultiplyAdd for float and double; c + (a * b) otherwise
Fortran.MultiplyAdd(a, b, c)             one operation of generated code, by the same two structures
```

- **Measured on one loop with the arithmetic as a type**: `double` under the
  strict structure gave `vmulpd` and `vaddpd`, with `vmulsd` and
  `vaddsd` for the last elements; under the fused one `vfmadd213pd` and
  `vfmadd213sd`; and `int` under the fused one `vpmulld` and `vpaddd`.
  No call and no check is left. Integers have nothing to fuse, as their
  products are exact, and take strict arithmetic's operation by
  themselves. The platform's own routines over spans are built the same
  way, an operator as a structure given to one loop.
- **Tests, for each arithmetic**: the `Simd` backend the `Scalar` one's bytes;
  `Scalar` under strict arithmetic the textbook's, so the reference
  compiler's; and `Scalar` under fused arithmetic judged by its error
  against the exact result. The theories the kernel has take the
  arithmetic as a parameter already. Where fused arithmetic's order
  follows the machine, each configuration it can take, a length of
  part or a number of sums under way, has a scalar definition of its
  own order, which the tests hold that configuration's bytes to.
- **A routine whose fused order differs in shape**, a sum taken in
  several parts, is more than one operation changed. Settled with
  `MATMUL`: the structure carries a constant the compiler drops for each
  arithmetic, `HasPartialSums`, and the routine's loops ask it where a
  part begins and ends.
- **Each family of routines in a file of its own**, the backends and the
  definitions of `MATMUL` together, with the sizes it is tuned by, so
  that a routine is tuned without touching another; built for `MATMUL`.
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
  third of it, and the built fused kernel to about a quarter.
- **A tile of 24 sums is slower alone, and faster packed.** Four vectors
  of rows by six columns, read where the first matrix lies, took 220 to
  244 ms: each step of the shared dimension reads it 8 kilobytes further
  on, a page of memory almost every time. With each block of it copied
  first into panels of 32 rows, each step reading the next 32 values,
  the same tile took 106 ms over five rounds, against 112 ms for the
  reference compiler's library, whose rounds went from 65 to 165, and
  157 ms for the built fused kernel.
- **The length of the parts**, against the reference compiler's order,
  by the exact referee: the mean error of every element of products of
  20 rows and 10 columns, values from 0 to 1, by how many products each
  element sums:

| Products summed | Strict | The library's order | Fused, parts of 64 | Fused, parts of 16 in blocks of 256 |
|---|---|---|---|---|
| 30 | 1.2e-16 | 5.6e-17 | 1.2e-16 | 7.2e-17 |
| 64 | 1.7e-16 | 5.7e-17 | 1.7e-16 | 7.1e-17 |
| 1,000 | 6.7e-16 | 6.6e-17 | 8.8e-17 | 7.1e-17 |
| 3,000 | 1.3e-15 | 9.0e-17 | 1.7e-16 | 8.5e-17 |

Values of both signs gave the same picture, parts of 16 in blocks of 256
nearer than the library's order from 1,000 products on. The library's
eight sums under way make it nearer on short sums, which parts of 64
cannot help, being one part. In time, over five rounds, the kernel's
structure unchanged: parts of 64, 184 ms; of 32, 188; of 32 in blocks of
256, 196; of 16 in blocks of 256, 204, with a pass over the product for
each block as tried; of 16 alone, 234; of 256 alone, 251; strict, 221;
the library, 124. A part as long as a larger block for the cache was the
slowest, so that letting the part follow the cache gained nothing there.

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
Left: the topology, plans worked out from it, threads, buffers each
thread keeps, shapes for other processors, and the routines of BLAS.

| Routines | Bound by | What they take |
|---|---|---|
| `MATMUL`; products of matrices, triangular solves and updates of rank k in the libraries translated | arithmetic: n³ operations over n² values | micro-kernels, packing, blocks for the caches, threads |
| `SUM`, `DOT_PRODUCT`, norms, each element by itself, the first and second levels of BLAS | memory: n operations over n values | routines that call nothing; enough sums under way, under fused arithmetic, for one sum; threads, for more of memory's speed; packing gains nothing |
| `TRANSPOSE`, sections with a step, `PACK`, `RESHAPE` | how memory is read | blocks for the cache, gathers and scatters; no arithmetic |

- **The topology is what the machine has, found once**: the vector
  instructions and widths the platform reports; the cores and the
  threads of each core; the sizes of the caches, which the platform does
  not report and the operating system does,
  `GetLogicalProcessorInformationEx` on Windows, `/sys/devices/system/cpu`
  on Linux, `sysctl` on macOS, with sizes of its own where none is
  given; later the nodes of memory of a machine of several processors,
  and devices beside the processor. The word is that of hwloc, Portable
  Hardware Locality.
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
  and the micro-kernel over a tile of the product held in registers, 4
  vectors of rows by 6 columns on this machine.
- **Micro-kernels are code, a few shapes made in advance**, each a
  routine that calls nothing, chosen as the plan is made by a type
  argument, as the arithmetic is; the platform's compiler builds each
  for the processor it runs on, which is what the reference compiler's
  copies for each kind of processor are for. Sizes of blocks and the
  number of threads are numbers, read once and kept `readonly`.
- **Strict arithmetic keeps its bits under all of it**: packing moves
  values, blocks and threads divide the product by its elements, and
  its micro-kernel adds each block's products to the element's sum so
  far, in order. Fused arithmetic sums a block from nothing and adds it,
  in parts of a length the plan chooses.
- **Threads are the process's to say: `FORTRANIA_KernelThreadCount`**, or
  `Fortrania.KernelThreadCount` in the application's settings, read
  once: 0, the default, for every core, any other number for that many;
  taken by a product large enough to pay for them. They divide the
  product's columns or rows and never a sum's terms, so one
  configuration gives the same bits run after run. Whether the threads
  of one core count as one is settled when they are built; a host that
  runs many contexts at once may want 1. A test of another setting than
  its project's runs in a process of its own.
- **Packing buffers are each thread's**, kept from one call to the next;
  the kernel keeps no other state, so that several contexts may call it
  at once.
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
  scalar backend's bytes; under fused, each configuration a plan can
  choose against a scalar definition of its own order, byte for byte,
  and each routine against the exact referee and the reference
  compiler's error, within a range.

## The plans, by what is changed

### Arithmetic

- **A product and a sum in one rounding.** Both compilers do it only
  where they target a processor that has the instruction, and never
  without optimization. The translation never does, and the platform's
  compiler does not on its own. Fused arithmetic does it, for `MATMUL`
  so far, and faster; nearer only with the sum in parts besides.
- **Division by a value that does not change, as a product by its
  reciprocal.** `-Ofast`, and ifx by default. Not the same bits, and
  not nearer: not planned.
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
  may choose for the machine. Built for `MATMUL`, in parts of 64, where
  it came two to nine times nearer the exact result over a thousand
  products; fusing alone came no nearer. Parts of 16 gathered in blocks
  of 256 came as near as the reference compiler's library at every
  length tried: [*Closing the gap to the reference compiler's
  library*](#closing-the-gap-to-the-reference-compilers-library).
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
  linear algebra. Built: strict arithmetic's routine of the kernel, blocked and
  over many elements at once with the definition's order kept in each,
  which the lowering calls for arrays whose rows lie together,
  [`docs/design/optimization.md`](../design/optimization.md). Planned:
  the blocks copied together before they are worked on, which was slower
  on the one processor tried and is to be tried on others; and a fused
  routine beside it. The widest vectors need nothing of the kernel: it
  takes the width the host gives the process, the design says how.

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
- **Parts of 16 in blocks of 256 done in the micro-kernel**, and not by a
  pass over the product for each block, as they were tried.
