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
- **Rows that lie apart are brought together by the kernel.**
  `FortranContext.MultiplyMatrices` has a form with a step between
  the rows of each matrix. It asks the kernel how many bytes of
  workspace such a product wants, `Kernel.GetWorkspaceBytes`, takes
  them from the context's block, and has the plan carried out with
  the steps. The plan is the whole product's, kept as any other.
  - **Rows that lie together go the way they went**, and one row, or
    one product in each sum, has no next row to lie apart from: the
    form without steps is called, which asks nothing more.
  - **How blocks of the rows are brought together, and what it
    costs**, is the kernel's design: [*The kernel takes sections whose
    rows lie
    apart*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#the-kernel-takes-sections-whose-rows-lie-apart).
  - **Tested**: that a context takes the bytes the kernel asks for
    such a product and counts them as the kernel's, and that one row
    given a step takes none; and a translated program of ten such
    products writes what the reference compiler's writes.
- **How the kernel takes a product goes by its size, and is its own
  design.** A product large enough is packed and taken by
  micro-kernels: [*A large product is packed and taken by
  micro-kernels*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#a-large-product-is-packed-and-taken-by-micro-kernels).
  One of few rows and few products is taken by plain loops: [*A very
  small product is taken by plain
  loops*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#a-very-small-product-is-taken-by-plain-loops).
  What lies between is taken by tiles that read the matrices where
  they lie. The sizes of its blocks, and what they were measured
  against, are under the first of those headings.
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
- **Nothing that grows with the matrices is on the stack.** The
  workspace is the heap's, and a product assigned to an array is
  worked out in that array, [`language-90.md`](language-90.md). What
  the kernel's routines keep there, some tens of kilobytes at most
  whatever the product, and a contender that kept a product of 8
  megabytes there, are in its design: [*Nothing that grows with the
  matrices is on the
  stack*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#nothing-that-grows-with-the-matrices-is-on-the-stack).
- **Nothing of it is kept from one product to the next but the block.**
  Every routine writes what it reads of its workspace; the tests fill it
  beforehand with what no product holds.
- **Tested**: a small product takes none; a large one's is the bytes its
  plan asks, counted as the kernel's, and serves the next product
  without the heap being asked again; a larger product replaces it by a
  larger, which a smaller one then uses.

## The kernel takes vectors of 512 bits where the processor has them

- **The kernel asks the processor, not the platform's preference**,
  which on some processors is for vectors of 256 bits where the
  processor has 512. Why, and what the wider vectors gain, is the
  kernel's design: [*The kernel takes vectors of 512 bits where the
  processor has
  them*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#the-kernel-takes-vectors-of-512-bits-where-the-processor-has-them).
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
- **The level is chosen as a program runs, not as it is translated**:
  the plain loop's result of a product is one setting away, with
  nothing translated again. Where nobody says, it is the kernel's own
  choice, `Higher`: the language leaves the order of such a function
  to whoever implements it, and the reference compiler's own library
  takes the larger products in an order of its own, so no result of
  the program's is given up by it.
- **What is set against the reference compiler says `Basic`**, the
  plain loop's bits:
  - **The runtime's tests and the translator's**, by the application's
    setting in each of the two projects.
  - **The conformance tool**, which writes that setting into the
    project of each program it builds.
  - **The corpus harness**, whose `tools/corpus/strict.pl` sets the
    option of the context in each program's host.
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
    name nothing of the runtime. The kernel is a library of its own,
    which knows nothing of Fortran, with a repository and a package of
    its own, and the runtime's package names that one as what it
    depends on.
  - **The kernel is entered by one class, `Kernel`**, made of its
    `KernelOptions`: the level of its arithmetic, and the most bits a
    vector may have. It gives plans, and what plans give;
    a level that is none there is, or fewer bits than none, it refuses
    as it is made. A context holds one. The runtime names five of the
    kernel's types and no other: `Kernel`, `KernelOptions`,
    `ArithmeticAccuracy`, a plan, `MatrixProductPlan`, and
    `SpecialFunctions`.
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
- **The kernel has micro-kernels for each width**, 128, 256 and 512
  bits, so that a width can be asked for, and the 128 bits of Arm
  tried on any machine. Their shapes, and the tool that writes them,
  are the kernel's: [*A large product is packed and taken by
  micro-kernels*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/optimization.md#a-large-product-is-packed-and-taken-by-micro-kernels),
  and for a fused product [*A fused product takes each sum in the
  order its level
  names*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/design/fused-arithmetic.md#a-fused-product-takes-each-sum-in-the-order-its-level-names),
  which has what the tile of 256 bits was tried against.
- **Tested**: how the setting and the variable are read and what is
  refused; that with nothing set the kernel follows the processor.
