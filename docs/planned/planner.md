# The planner: what is planned

What a context of the runtime is to say of how the kernel works for it:
its threads and memory, which kernel, and what the translator takes of
it. One of the parts of what is planned, which
[`PLANNED.md`](../../PLANNED.md) lists. The planner itself is the
kernel's and is planned in its repository, with what a plan is made
from, what a kernel and a plan promise, and the file of a plan:
[`docs/planned/planner.md`](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/planner.md).

## Threads, memory, and what a context says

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

## Which kernel works for a context

- **A context is to say which kernel works for it, and how, when it is
  made.** How is built for the level of fused arithmetic and the most
  bits of a vector, `docs/design/optimization.md`; which kernel is
  booked, and not built: the kernel is a library of its own now, and
  no interface is written until a second kernel gives it a shape.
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
  - **A kernel says what it promises, and a plan what it holds to**:
    strict, ordered, floored or unrated, which its repository has,
    [`docs/planned/planner.md`, *Kernels and plans, and what each
    promises*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/planner.md#kernels-and-plans-and-what-each-promises).
    A context says what it will take, and a plan that promises less is
    refused as the context is made.

## The translator's part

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
- **What is tested here is what a translation hands over**: the
  runtime's tests and the translator's hold `MATMUL` to the reference
  compiler's results at `Basic`, [`docs/design/optimization.md`, *The
  kernel takes vectors of 512 bits where the processor has
  them*](../design/optimization.md#the-kernel-takes-vectors-of-512-bits-where-the-processor-has-them),
  which has everything that chooses it.
  The kernel's own tests, the libraries it is checked against and the
  processors it is measured on are its repository's:
  [`docs/planned/planner.md`, *The tests, the libraries beside, and
  other
  processors*](https://github.com/dracocephalum/dc-numerics/blob/main/docs/planned/planner.md#the-tests-the-libraries-beside-and-other-processors).
