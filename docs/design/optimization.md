# Optimization

What of the runtime is written for speed over many elements at once: its
kernel, and of it what is built. One of the parts of the design, which
[`DESIGN.md`](../../DESIGN.md) lists. The rest is planned in
[`docs/planned/optimization.md`](../planned/optimization.md), with what
compilers were measured to do, and the kernel's plan in
[`docs/planned/language-90.md`, *Speed, afterwards: the
kernel*](../planned/language-90.md#speed-afterwards-the-kernel).

## The kernel's routines give the textbook's bits, as fast as that allows

The kernel is `FortranKernel`, internal to the runtime, and the generated
code reaches its routines through `Fortran`, as it reaches the rest of the
runtime. What is built of it is of the standard tier: every operation
rounded where the program writes it, and every sum taken from nothing in the
definition's order. So it works on many results at once and never on the
terms of one result at once; a product and a sum are two instructions,
never one.

- **Each routine has a plain counterpart**, `FortranKernel.Plain`, which says
  what its result is one element at a time, and which a processor without
  vectors runs instead. The tests hold every routine to its counterpart's
  bytes: at every size around the width of the processor's vectors and
  around the kernel's blocks, with columns further apart than their rows
  need, with values over sixty powers of two, and with values that are no
  number, infinite, or zeros of either sign. Taking the order of one block's
  additions back to front fails them, which is what they are for.
- **The vectors are the platform's own, of the width it chooses**,
  `Vector<T>`, which the platform's compiler turns into the processor's
  instructions; a narrower one or a wider one changes the speed and not a
  bit.
- **The width is the host's to widen, not the runtime's.** Where a
  processor slows its clock for its widest vectors, as Intel's of the
  Cascade Lake generation do, the platform holds `Vector<T>` to 256 bits.
  A host that wants the 512 sets `DOTNET_PreferredVectorBitWidth=512` and
  `DOTNET_MaxVectorTBitWidth=512` for its process; the first alone widens
  the platform's own routines and not `Vector<T>`. It is the process's
  choice, since the slower clock is every thread's, and the kernel takes
  whatever width it is given. The tests pass at both.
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
  the copies 638 ms; with vectors of 512 bits, 226 ms against 323 ms. To
  be tried again on other processors before it is given up.

Measured on that machine, an Intel processor of the Cascade Lake
generation, a product of two matrices of 1,024 by 1,024 in double
precision:

| Worked out by | Time |
|---|---|
| The translation's loops, before the kernel | 6.2 s |
| The reference compiler's loops, in line at `-O2` | 1.3 s |
| The kernel, called from a translated program, three runs | 0.38 to 0.55 s |
| The same, with vectors of 512 bits, two runs | 0.27 to 0.30 s |
| The reference compiler's library, without optimization | 0.06 s |

The library is free to take its sums in another order, which its results
show it does, and the standard tier is not. Small products cost the kernel
no more than loops: at two by two and three by three a call took about as
long as the loops it stands for, and at eight by eight a tenth of their
time.
