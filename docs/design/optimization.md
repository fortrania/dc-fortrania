# Optimization

What of the runtime is written for speed over many elements at once: its
kernel, and of it what is built. One of the parts of the design, which
[`DESIGN.md`](../../DESIGN.md) lists. The rest is planned in
[`docs/planned/optimization.md`](../planned/optimization.md), with what
compilers were measured to do, and the kernel's plan in
[`docs/planned/language-90.md`, *Speed, afterwards: the
kernel*](../planned/language-90.md#speed-afterwards-the-kernel).

## The kernel's routines give the textbook's bits, as fast as that allows

The kernel is `FortranKernel`, internal to the runtime: the routines that
work over many elements at once, behind `Fortran`, the runtime's core,
which is what generated code calls. Not a kernel of SPICE's, which is a
file of data. What is built of it is of strict arithmetic: every operation
rounded where the program writes it, and every sum taken from nothing in the
definition's order. So it works on many results at once and never on the
terms of one result at once; a product and a sum are two instructions,
never one.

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
  Fused arithmetic, planned, which may change bits, is another structure,
  and the same loops: [`docs/planned/optimization.md`, *In the runtime:
  backends as classes, arithmetic as a
  type*](../planned/optimization.md#in-the-runtime-backends-as-classes-arithmetic-as-a-type).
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

- **Blocks for the cache, tiles for the registers.** The shared dimension
  is taken 64 at a time, and the rows 512 at a time, so that the part of
  the first matrix being worked on stays in the processor's caches while the
  columns of the product go by. Within a block, a tile of the product two
  vectors tall and four columns wide is kept in registers, eight sums under
  way at once, and the elements of the first matrix are read as they lie.
  Each element of the product still has its products added in order: block
  after block, and within a block one after another.
- **The product starts from zeros**, as the loops' sums start from nothing,
  so an element whose products are none is zero, and the first product is
  added to a zero, as the textbook has it.
- **The sizes were measured**, on a machine of the x64 architecture whose
  vectors take four doubles, against the other shapes tried, 128 by 256,
  256 by 64, 512 by 32 and 128 by 1,024: each was slower on the largest
  product, by up to half, and none clearly faster on the smaller ones,
  where runs of one shape differed from each other by a fifth.
- **The first matrix is read where it lies, not copied together first.**
  Copying each block into a buffer laid out as the inner loop reads it,
  with tiles of two, three and four vectors, gave the same bits and was
  slower on that machine, every shape tried: by five rounds taken in turn
  on the largest product, the kernel as it is took 523 ms, and the best of
  the copies 638 ms; with vectors of 512 bits, 226 ms against 323 ms. The
  reference compiler's library on that machine has no function that keeps
  a block of that size on its stack, which says nothing of one it takes
  from the heap. To be tried again on other processors before it is given
  up.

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
