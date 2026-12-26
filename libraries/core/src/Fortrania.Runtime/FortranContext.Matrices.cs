// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Numerics;
using Dracocephalum.Numerics;
using Dracocephalum.Numerics.Kernels;

namespace Fortrania.Runtime;

/// <content>
/// What generated code calls for a product of matrices: the context has
/// the kernel plan it, brings the workspace the plan asks for from its
/// heap, and has the kernel carry the plan out.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
sealed unsafe partial class FortranContext
{
    // The workspace the kernel's routines pack into, kept from one product
    // to the next and replaced by a larger when one is wanted: a block of
    // this size taken anew for each product is asked of the system every
    // time. Given back with everything else of the context's heap.
    // The kernel as this context has it, made of what the context's
    // options and the process say, and the same for the context's life.
    private readonly Kernel _kernel;

    /// <summary>
    /// Gets the level of accuracy this context's numerical work is held
    /// to, which the kernel was made with: what chooses between two
    /// routines of one function where there are two.
    /// </summary>
    internal ArithmeticAccuracy ArithmeticAccuracy => _kernel.Options.ArithmeticAccuracy;

    // How many plans are kept, a power of two: each shape has one place
    // among them, and takes it from whatever was there.
    private const int PlannedProductCount = 8;

    // The plans of the products last asked for, by their sizes: a program
    // takes the same few shapes over and over, and planning one costs as
    // much as a product of 3 by 3 does. A plan follows from the settings,
    // the type and the sizes alone, and the settings never change.
    private readonly PlannedMatrixProduct[] _plannedProducts = new PlannedMatrixProduct[PlannedProductCount];

    private byte* _kernelWorkspace;
    private long _kernelWorkspaceBytes;

    /// <summary>Gives the product of two matrices, as <c>MATMUL</c> does: each element the sum of the products along the dimension the two share, from nothing, in order.</summary>
    /// <typeparam name="T">The type of an element: a real of either precision, or an integer.</typeparam>
    /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
    /// <param name="rows">How many rows the first matrix and the product have; a matrix of one row is a vector given first.</param>
    /// <param name="columns">How many columns the second matrix and the product have; a matrix of one column is a vector given second.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <remarks>
    /// A large product is packed before it is worked on, into memory of
    /// this context's heap, counted as <see cref="FortranHeapUsage.KernelWorkspace"/>:
    /// up to a few megabytes, by the sizes of the processor's caches and
    /// not of the matrices.
    /// </remarks>
    public void MultiplyMatrices<T>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared)
        where T : unmanaged, INumber<T>
    {
        ref var kept = ref _plannedProducts[(rows + (3 * columns) + (5 * shared)) & (PlannedProductCount - 1)];
        if (!kept.IsOf(typeof(T), rows, columns, shared))
        {
            kept = new(typeof(T), rows, columns, shared, _kernel.PlanMultiplyMatrices<T>(rows, columns, shared));
        }

        var plan = kept.Plan;
        Kernel.MultiplyMatrices(plan, left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, plan.WorkspaceBytes > 0 ? TakeKernelWorkspace(plan.WorkspaceBytes) : null);
    }

    /// <summary>Gives the product of two matrices, as <c>MATMUL</c> does, the rows of either lying any whole number of elements apart, as those of a section with a step do.</summary>
    /// <typeparam name="T">The type of an element: a real of either precision, or an integer.</typeparam>
    /// <param name="left">The first element of the first matrix.</param>
    /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next; below zero where the rows are taken backwards.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix.</param>
    /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next; below zero where the rows are taken backwards.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
    /// <param name="rows">How many rows the first matrix and the product have; a matrix of one row is a vector given first.</param>
    /// <param name="columns">How many columns the second matrix and the product have; a matrix of one column is a vector given second.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <remarks>
    /// The same bits as the product of copies whose rows lie together:
    /// blocks of the rows are brought together in the workspace, half a
    /// megabyte of each matrix at a time or one column of the second
    /// where that is longer, and never a matrix whole for its size.
    /// </remarks>
    public void MultiplyMatrices<T>(T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared)
        where T : unmanaged, INumber<T>
    {
        // Rows that lie together go the way that asks nothing more: the
        // smallest products are counted in what they do before their loops.
        if ((leftRowStride == 1 || rows <= 1) && (rightRowStride == 1 || shared <= 1))
        {
            MultiplyMatrices(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
            return;
        }

        ref var kept = ref _plannedProducts[(rows + (3 * columns) + (5 * shared)) & (PlannedProductCount - 1)];
        if (!kept.IsOf(typeof(T), rows, columns, shared))
        {
            kept = new(typeof(T), rows, columns, shared, _kernel.PlanMultiplyMatrices<T>(rows, columns, shared));
        }

        var plan = kept.Plan;
        var bytes = Kernel.GetWorkspaceBytes<T>(plan, leftRowStride, rightRowStride, rows, columns, shared);
        Kernel.MultiplyMatrices(plan, left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared, TakeKernelWorkspace(bytes));
    }

    // The workspace, of at least the bytes wanted, on a line of the cache;
    // nothing where none are wanted. What it held is not kept: every
    // routine of the kernel writes what it reads of it.
    private byte* TakeKernelWorkspace(long bytes)
    {
        if (bytes <= 0)
        {
            return null;
        }

        if (bytes > _kernelWorkspaceBytes)
        {
            if (_kernelWorkspace != null)
            {
                Heap.FreeBlock(_kernelWorkspace);
                _kernelWorkspace = null;
                _kernelWorkspaceBytes = 0;
            }

            _kernelWorkspace = Heap.AllocateBlock(FortranHeapUsage.KernelWorkspace, bytes, 64, zeroed: false);
            _kernelWorkspaceBytes = bytes;
        }

        return _kernelWorkspace;
    }
}
