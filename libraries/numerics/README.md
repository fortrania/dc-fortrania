# numerics

Kernels of numerical work over many elements at once, in vectors, with the
order of every sum defined and its result the same on every machine.

| | |
|---|---|
| Category | `libraries/` |
| Kind | library |
| Solution | `Dracocephalum.Numerics.slnx` |
| Projects | `src/Dracocephalum.Numerics`, `test/Dracocephalum.Numerics.Tests` |

## What it does

It works out the product of two matrices, of reals of either precision and
of integers, where they lie or in sections whose rows lie apart: planned
for its sizes, taken by the vectors the processor has, and held to a level
of accuracy the caller names. It knows nothing of Fortran, and reads no
setting and no environment variable: whoever calls it says what it is to
work by. The runtime of [`core`](../core/README.md) is its first caller.

It is here until it has a repository of its own, where the benchmarks and
the tool that writes its micro-kernels are to go with it.

## Use it

    var kernel = new Kernel(new KernelOptions(ArithmeticAccuracy.Higher));
    var plan = kernel.PlanMultiplyMatrices<double>(rows, columns, shared);
    Kernel.MultiplyMatrices(plan, left, rows, right, shared, product, rows, columns, shared, workspace);

- **`Kernel`** is the one way in, made of its **`KernelOptions`**: the
  level, and the most bits a vector may have. Made with nothing said it
  takes `Higher` and every width the processor has.
- **`ArithmeticAccuracy`** is the level. `Basic` is the plain loop's
  result to the bit; `Medium`, `High`, `Higher` and `Highest` each take a
  sum in an order of their own, a product and its sum rounded once, and
  put a ceiling on a sum's error whatever its length.
- **A plan says how many bytes of workspace it wants**, and the caller
  brings them: the kernel takes no memory of its own.
- **Matrices are given by address**, with how far apart their columns
  lie, and their rows where those lie apart.

## Run it

    dotnet build Dracocephalum.Numerics.slnx --nologo -v:q
    dotnet test  Dracocephalum.Numerics.slnx

The tests are some forty thousand and take several minutes: nearly all
of them hold each routine, in each kind of vector, to the bits of the
plain definition of its order.

## Configuration

None. It reads nothing of the process.

## Notes

- **It is not a package of its own yet.** Its assembly goes out inside
  the runtime's package, and the runtime references this project by its
  path, which [`TODO.md`](../../TODO.md) lists to be undone.
- **Two files are written by a tool**,
  [`tools/microkernels`](../../tools/microkernels/README.md), and never
  by hand: the micro-kernels, `MatrixProduct.MicroKernels.g.cs` and
  `MatrixProduct.OrderedMicroKernels.g.cs`.
- **What it does and why** is in
  [`docs/design/optimization.md`](../../docs/design/optimization.md) and
  [`docs/design/fused-arithmetic.md`](../../docs/design/fused-arithmetic.md),
  with the ceiling each level puts on a sum's error; what is planned, in
  [`docs/planned/optimization.md`](../../docs/planned/optimization.md).
- **It is set against compilers and libraries** by
  [`tools/benchmarking`](../../tools/benchmarking/README.md).
