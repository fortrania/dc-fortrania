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

## Two tiers, and the rule between them

- **The standard tier is as fast as it can be made, and gives the
  textbook's bits.** Every operation is rounded where the program writes
  it, a sum is taken from nothing in the order the definition has, and
  parentheses are kept. That is also what the reference compiler gives
  without optimization, or where it writes an operation in line, which
  is what every result here is set against. Anything that keeps those
  bits belongs in this tier, and is what every program gets: blocking
  for the cache, many elements at once where each is worked out alone,
  loops taken in another order where every element still sees its
  operations in the same one.
- **The fused tier may change the last bits** for speed and, where it
  can, for accuracy: a product and a sum in one rounding, a sum taken in
  several parts at once. Measured on `MATMUL`, the reference compiler's
  library, which does both, came nearer the exact sum than the
  textbook's order, by a factor that grew with the length summed, about
  four at a thousand.
- **It is to become the default**, as the platform uses the instructions
  a processor has without being asked, once its routines are built and
  measured. A program is then given the textbook's bits by choosing the
  standard tier, and whatever is set against the reference compiler
  chooses it: the comparisons of the libraries translated, the tests of
  the translator, and the programs tried against the reference
  compiler's. Until then the standard tier is the default.
- **Each tier is set against one thing, and the two make a chain.** The
  reference compiler's optimized build has no one answer to match: its
  digits are its processor's and its options'. So:
  - **The standard tier is set against the reference compiler**, bit for
    bit, as everything here is, and [`VARIANCES.md`](../../VARIANCES.md)
    has every place it is not. Numbers are compared there by this tier.
  - **The fused tier is set against the standard tier**, both measured
    against the exact result by the exact referee the kernel's plan has.
    It is to come at least as near: its mean error over the tests no
    larger, its largest no larger, and its bound no larger where one is
    known. Some elements may come out further than the standard tier's
    while the whole comes nearer; that is what nearer means for a sum.
  - **So a routine of the fused tier is no variance**: nearer than the
    standard tier is nearer than the reference compiler without
    optimization. What it does and how near it came is its design, in
    `docs/design/optimization.md` when it is built.
  - **The libraries translated judge it too, by their own tests.**
    Before the fused tier becomes the default, every test a library
    translated passes with the standard tier passes with the fused one:
    the toolkit's test families, each with the tolerance its authors
    chose, and the test programs of the linear algebra routines, each
    with its threshold on the ratio of a residual. There is no one
    number of digits that makes a result as good as another; those
    tests say what is good enough for what each library computes, and
    catch what a mean over a routine's tests hides. They are run where
    the libraries are, by hand, as they are today.
- **What nearness does not settle is written down.** A value that is not
  a number, an infinity, the sign of a zero, and where a result
  overflows or comes out too small for the type, are the standard
  tier's in the fused tier too. Where they cannot be, a product and a
  sum in one rounding that does not overflow where the product alone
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
  and taking a plain path where it is not. What the path gives is the
  question. A narrower register, or none, costs speed and changes no
  bit, as every element keeps its order. A product and a sum without
  the instruction are either taken in two roundings, the plain routine,
  which then gives other bits on that machine than on the next; or in
  one rounding all the same, which the platform's
  `Math.FusedMultiplyAdd` does in software where the processor cannot,
  slower and with the same bits. The second keeps a program's digits
  the same on every machine, which is what the tier's sums in a fixed
  number of parts are for, and is the one planned; the first is a
  setting for those who want the speed instead. The processors without
  the instruction are few: every one of 64-bit ARM, those of the x64
  architecture made since 2013, and IBM's of the z family that the
  platform runs on all have it.
- **How a program chooses a tier** is settled with the fused tier's
  first routine. Two ways are at hand: a switch the process reads once,
  as the kernel's plan has it; or a class of the runtime's that derives
  from `Fortran` and hides some of its members, which a generated file
  takes in by a second `using static` line beside the first. The second
  was tried: C# then calls the derived class's member wherever both
  fit, and the base's everywhere else. A test would hold every hiding
  member to the parameters of the one it hides, since a member that
  differs is passed over without a word.
- **Neither tier changes what the language fixes.** What a program is
  told by its results beyond their last bits, a count of calls, a sign,
  a not-a-number, is the reference compiler's without optimization, or
  a row of [`VARIANCES.md`](../../VARIANCES.md).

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
  compiler does not on its own. Planned for the fused tier, where it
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
  default, in a loop, in `SUM` and in `DOT_PRODUCT`. The standard tier
  keeps the order; the fused tier is to take a sum in a fixed number of
  parts, the same whatever the processor, so that it is the same bits
  on every machine, as the kernel's plan has it.
- **Many elements at once, each worked out alone.** Both compilers at
  `-O2` and above; it changes no bits, and the standard tier is to do
  it wherever a measurement shows it pays.
- **`MATMUL`.** The reference compiler's library takes several sums at
  once, in an order it picks for the processor as the program runs, and
  writes the product in line, in the definition's order, only where it is
  small or `-finline-matmul-limit` asks; three forms with `TRANSPOSE` it
  never writes in line: [`VARIANCES.md`, *Where a result is one of
  several*](../../VARIANCES.md#where-a-result-is-one-of-several). ifx has
  its own order, and `/Qopt-matmul` hands the product to a library of
  linear algebra. Built: the standard routine of the kernel, blocked and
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
  translation takes it as the program runs. Planned, for the standard
  tier: a constant expression worked out as the reference compiler works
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
  it. A setting that lets the standard tier assume it, and work over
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
values and does not compute them, and whatever computes exactly, is the
standard tier's. Only a sum or a product of reals over many elements,
whose order is its rounding, is the fused tier's. The table is of what a
translated program does over many elements, by that rule; none of it is
built yet.

| Pattern | Where it is met | Tier |
|---|---|---|
| Each element by itself | `A = B + C * D`; `ABS`, `SIGN`, `MIN` and `MAX` of two, `INT`, `REAL`, `NINT`; `IAND`, `ISHFT`, `BTEST`; complex values by the formulas a single one is worked out by | standard |
| Values moved, not computed | a fill, a copy, a zeroing; the copy of a section given to a procedure and back; `TRANSPOSE`, in blocks for the cache; `RESHAPE`, `SPREAD`, `CSHIFT`, `EOSHIFT`, `PACK`, `UNPACK` | standard |
| A mask | `WHERE`, `MERGE` | standard |
| Exact over all elements | `MAXVAL`, `MINVAL`, `MAXLOC`, `MINLOC`, the first of equals kept; `COUNT`, `ANY`, `ALL`; `SUM` and `PRODUCT` of integers, which wrap the same in any order | standard |
| Text | `INDEX`, `SCAN`, `VERIFY`; comparison with blanks after the shorter; `LEN_TRIM`, a search from the end; `ADJUSTL`, `ADJUSTR`; the platform's searches over spans already work on many characters at once | standard |
| Elements apart | a section with a step, and an array as a subscript, by the processor's gathers and scatters, where a measurement shows they pay | standard |
| Input and output | the bytes of a file of the other order turned; many numbers to and from text | standard |
| Loops of the kind of the basic linear algebra routines, in the libraries translated | `Y = Y + A * X`, scaling, copying, swapping, rotating; the place of the largest; a product of a matrix and a vector, and a rank-one update, column by column; a triangular solve, column by column; each element in its own order | standard |
| The same, summing | a dot product, a norm, a sum of absolute values | fused |
| A polynomial of each element | Horner's rule, element by element | standard; with a product and a sum in one rounding, fused |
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
  elements in another order, so it is the fused tier's at most; and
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
