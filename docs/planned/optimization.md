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
  machine as the fallback below does, or accuracy for speed, if one
  ever should. Each is in the routine's
  design, with what it gave up, measured; and where the reference
  compiler makes the same trade, or the other, by which option, that is
  set beside it, as this file sets its options beside what is planned.
- **It falls back where the processor lacks an instruction**, as the
  platform's own routines do, asking whether the instruction is there
  and taking the scalar backend where it is not. What that gives is the
  question. A narrower register, or none, costs speed and changes no
  bit, as every element keeps its order. A product and a sum without
  the instruction are either taken in two roundings, as strict
  arithmetic takes them, which then gives other bits on that machine
  than on the next; or in
  one rounding all the same, which the platform's
  `Math.FusedMultiplyAdd` does in software where the processor cannot,
  slower and with the same bits. The second keeps a program's digits
  the same on every machine, which is what fused arithmetic's sums in a fixed
  number of parts are for, and is the one planned; the first is a
  setting for those who want the speed instead. The processors without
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
- **Fused arithmetic guarantees Fortrania's choice, the same everywhere.**
  Fortrania chooses what is fused and in what order, routine by
  routine, under the rule above of coming at least as near the exact
  result, and fixes it: the same bits on every machine and every
  backend. So a fused order never follows the width of the processor's
  vectors, and the scalar backend fuses too, in software where the
  processor has no instruction, as the fallback above has it.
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
interface and the strict structure, and `MATMUL` in a file of its own,
[`docs/design/optimization.md`](../design/optimization.md). Left: the
fused structure, the switch the dispatch reads, and `Fortran.MultiplyAdd`.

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
  arithmetic as a parameter already.
- **A routine whose fused order differs in shape**, a sum taken in
  several parts, is more than one operation changed. The structure may
  carry a constant the compiler drops for each arithmetic, or the routine have
  a body for each; settled with the first such routine.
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
  platform has vectors; else `Scalar`. Every backend gives an
  arithmetic's bits, so falling back changes only speed, a device out of
  memory or its driver failing included; and so a device that cannot give
  an arithmetic's bits for a routine declines it, and never gives
  something near them.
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

## The plans, by what is changed

### Arithmetic

- **A product and a sum in one rounding.** Both compilers do it only
  where they target a processor that has the instruction, and never
  without optimization. The translation never does, and the platform's
  compiler does not on its own. Planned for fused arithmetic, where it
  makes a result nearer the exact one and faster.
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
  keeps the order; fused arithmetic is to take a sum in a fixed number of
  parts, the same whatever the processor, so that it is the same bits
  on every machine, as the kernel's plan has it.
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
whose order is its rounding, is fused arithmetic's. The table is of what a
translated program does over many elements, by that rule; none of it is
built yet.

| Pattern | Where it is met | Arithmetic |
|---|---|---|
| Each element by itself | `A = B + C * D`; `ABS`, `SIGN`, `MIN` and `MAX` of two, `INT`, `REAL`, `NINT`; `IAND`, `ISHFT`, `BTEST`; complex values by the formulas a single one is worked out by | strict |
| Values moved, not computed | a fill, a copy, a zeroing; the copy of a section given to a procedure and back; `TRANSPOSE`, in blocks for the cache; `RESHAPE`, `SPREAD`, `CSHIFT`, `EOSHIFT`, `PACK`, `UNPACK` | strict |
| A mask | `WHERE`, `MERGE` | strict |
| Exact over all elements | `MAXVAL`, `MINVAL`, `MAXLOC`, `MINLOC`, the first of equals kept; `COUNT`, `ANY`, `ALL`; `SUM` and `PRODUCT` of integers, which wrap the same in any order | strict |
| Text | `INDEX`, `SCAN`, `VERIFY`; comparison with blanks after the shorter; `LEN_TRIM`, a search from the end; `ADJUSTL`, `ADJUSTR`; the platform's searches over spans already work on many characters at once | strict |
| Elements apart | a section with a step, and an array as a subscript, by the processor's gathers and scatters, where a measurement shows they pay | strict |
| Input and output | the bytes of a file of the other order turned; many numbers to and from text | strict |
| Loops of the kind of the basic linear algebra routines, in the libraries translated | `Y = Y + A * X`, scaling, copying, swapping, rotating; the place of the largest; a product of a matrix and a vector, and a rank-one update, column by column; a triangular solve, column by column; each element in its own order | strict |
| The same, summing | a dot product, a norm, a sum of absolute values | fused |
| A polynomial of each element | Horner's rule, element by element | strict; with a product and a sum in one rounding, fused |
| A sum over all elements | `SUM`, `PRODUCT` and `DOT_PRODUCT` of reals; a running sum | fused |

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
