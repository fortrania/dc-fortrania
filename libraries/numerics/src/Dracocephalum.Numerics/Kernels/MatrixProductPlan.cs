// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

namespace Dracocephalum.Numerics.Kernels;

/// <summary>
/// How the kernel is to take one product of matrices, worked out from its
/// sizes before any of it is done, so that the caller can bring the memory
/// it asks for: as a routine of LAPACK is first asked how much workspace
/// it wants, and then given it.
/// </summary>
/// <remarks>
/// The kernel takes no memory of its own for a product. Whoever calls it
/// says where the workspace comes from and how long it is kept: a caller
/// may take it from a heap of its own and keep it from one product to the
/// next. A plan is a value: it may be kept, and given back for any
/// product of the sizes it was made for. What it holds beside the bytes
/// it asks for is the kernel's own, and may change from one version to
/// the next. <c>docs/design/optimization.md</c> has why.
/// </remarks>
public readonly record struct MatrixProductPlan
{
    /// <summary>Initializes a new instance of the <see cref="MatrixProductPlan"/> struct.</summary>
    /// <param name="routine">Which routine takes the product.</param>
    /// <param name="order">The order of each element's sum, where the routine takes one.</param>
    /// <param name="vectors">The vectors the routine's micro-kernels work in, where it has them.</param>
    /// <param name="workspaceBytes">How many bytes of workspace the routine wants.</param>
    internal MatrixProductPlan(MatrixProductRoutine routine, SummationOrder order, MicroKernelShape.VectorKind vectors, long workspaceBytes)
    {
        Routine = routine;
        Order = order;
        Vectors = vectors;
        WorkspaceBytes = workspaceBytes;
    }

    /// <summary>Gets how many bytes of workspace the routine wants, on a line of the cache; none for most small products.</summary>
    public long WorkspaceBytes { get; internal init; }

    /// <summary>Gets which routine takes the product.</summary>
    internal MatrixProductRoutine Routine { get; init; }

    /// <summary>Gets the order of each element's sum, where the routine takes one.</summary>
    internal SummationOrder Order { get; init; }

    /// <summary>Gets the vectors the routine's micro-kernels work in, where it has them.</summary>
    internal MicroKernelShape.VectorKind Vectors { get; init; }
}
