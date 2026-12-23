# Optimization: what is planned

What compilers do to make a program faster, set against what the
translation does, and what is to be done of each. One of the parts of what
is planned, which [`PLANNED.md`](../../PLANNED.md) lists. What is built of
it on the runtime's side is in
[`docs/design/optimization.md`](../design/optimization.md).

The kernel these plans lean on is a library of its own, and what was
measured of it and is planned for it is in its repository:
[`docs/planned/optimization.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/optimization.md). Its
place in the language's plan is [`language-90.md`, *Speed, afterwards:
the kernel*](language-90.md#speed-afterwards-the-kernel). What a context
is to say of the plans a kernel works to is in [`planner.md`](planner.md).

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
    `docs/design/fused-arithmetic.md` when it is built.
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

Three things are chosen apart: what the code a program wrote is held
to; how carefully the kernel takes what is handed to it; and what works
it all out, the backend, which is speed alone and the platform's.
Compilers join them in one option, as `-Ofast`, ifx's default and
nvfortran's `-fast` do, which is where their surprises come from.

- **Code as written keeps its order: that is the guarantee.** Every
  operation IEEE 754 defines, the four of arithmetic and the square
  root among them, is rounded once, where and in the order the program
  writes it, parentheses kept, and a sum is taken from nothing in the
  order written. The language lets a compiler take more freedom than
  that; the translation takes none of it. Where IEEE 754 leaves a
  result open, as it does the mathematical functions, the reference
  compiler's result is the one set against, and
  [`VARIANCES.md`](../../VARIANCES.md) has where it is not met.
- **Within that order nothing is held back, and nothing is to be
  chosen.** Whatever leaves every element's order alone is done unless
  a program says not to, as constants of text are kept once: loops run
  as one, a product used as it is made, elements taken many at once in
  vectors, a loop handed to the kernel in the order it was written. So
  there is no level of optimization here. What of this the translation
  does today, and what is planned, is in [*The plans, by what is
  changed*](#the-plans-by-what-is-changed).
- **The kernel has a level, `ArithmeticAccuracy`**, of what is handed
  to it by name: `MATMUL` today. `Basic` is the plain loop's result to
  the bit, strict arithmetic. Each level above it is fused arithmetic,
  a product and its sum rounded once and a sum taken in an order of the
  kernel's, and promises nearness: a ceiling on a sum's error, and one
  result on every machine within one version. `Higher` where nobody
  says. The language leaves the order of such a function to whoever
  implements it, and the reference compiler's own library takes the
  larger products in an order of its own, so no result of the
  program's is given up by it. [*How near fused arithmetic comes: a
  level, and an order for each
  sum*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/optimization.md#how-near-fused-arithmetic-comes-a-level-and-an-order-for-each-sum)
  has the levels.
- **A loop the program wrote is never given a level's order.** Handed
  to the kernel, it is taken in the order written, whatever the level.
- **The level is chosen as a program runs, not as it is translated**:
  `FORTRANIA_KernelArithmeticAccuracy`, or
  `Fortrania.KernelArithmeticAccuracy` in the application's settings,
  or a context's own option. So the plain loop's result of a product is
  one setting away, with nothing translated again. What is set against
  the reference compiler says `Basic`: the runtime's tests and the
  translator's, by their projects' settings, and the programs the
  conformance tool translates.
- **There is no switch that fuses the code a program wrote.** A product
  and a sum the program wrote, joined into one rounding, is no longer
  what was written: it relaxes the order, as other compilers do unless
  told not to and this one does not. A mode that did would make of
  this one more of them; an idea, and far off. The switch there was,
  `FORTRANIA_EnableFusedArithmetic`, reached the kernel and nothing
  else, and the level has taken its place.
  - **What was measured for it stands for any setting read once**: the
    platform's compiler, given a field read once and kept `readonly`,
    in a helper written in line in a tight loop, left no check in the
    code it recompiled with full optimization; a method marked to be
    compiled for speed at its first call, and compiled before the
    field was read, kept the check in the loop, on every element.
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

### In the runtime: backends as classes, arithmetic as a type

Each routine of the kernel has one body for each backend, and the
arithmetic is a type parameter, a structure the platform's compiler
builds the body for once for each arithmetic, so that one loop serves
both. Built, with the product of matrices:
[`docs/design/optimization.md`, *The kernel's routines give the
textbook's bits at their first level, as fast as that
allows*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#the-kernels-routines-give-the-textbooks-bits-at-their-first-level-as-fast-as-that-allows).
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
  [`docs/design/fused-arithmetic.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/fused-arithmetic.md).
  `SUM` and `DOT_PRODUCT` are to take the same orders.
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
