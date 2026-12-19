// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Fortrania.Runtime;

/// <summary>
/// How the kernel is to take one product of matrices, worked out from its
/// sizes before any of it is done, so that the caller can bring the memory
/// it asks for: as a routine of LAPACK is first asked how much workspace
/// it wants, and then given it.
/// </summary>
/// <param name="Routine">Which routine takes the product.</param>
/// <param name="Order">The order of each element's sum, where the routine takes one.</param>
/// <param name="Vectors">The vectors the routine's micro-kernels work in, where it has them.</param>
/// <param name="WorkspaceBytes">How many bytes of workspace the routine wants, on a line of the cache; none for most small products.</param>
/// <remarks>
/// The kernel takes no memory of its own for a product. Whoever calls it
/// says where the workspace comes from and how long it is kept: a context
/// takes it from its heap and keeps it from one product to the next.
/// <c>docs/design/optimization.md</c> has why.
/// </remarks>
internal readonly record struct MatrixProductPlan(
    MatrixProductRoutine Routine,
    SummationOrder Order,
    MicroKernelShape.VectorKind Vectors,
    long WorkspaceBytes);
