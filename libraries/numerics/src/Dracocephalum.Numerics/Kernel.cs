// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using Dracocephalum.Numerics.Kernels;

namespace Dracocephalum.Numerics;

/// <summary>
/// The kernel as whoever uses it holds it: made once of what it is to work
/// by, and asked from then on for plans and for what the plans give.
/// </summary>
/// <remarks>
/// It is the one place the kernel is entered by. What it is made of is
/// settled as it is made and the same for its life: whoever wants another
/// makes another kernel. It keeps nothing of a product from one call to
/// the next and may be shared; the workspace a plan asks for is the
/// caller's to bring, so that whoever calls says where memory comes from.
/// A plan is a value: it may be kept, and given back for any product of
/// the sizes it was made for.
/// </remarks>
public sealed unsafe class Kernel
{
    /// <summary>Initializes a new instance of the <see cref="Kernel"/> class.</summary>
    /// <param name="options">What it is to work by.</param>
    /// <exception cref="ArgumentNullException">There are no options.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The level is none there is, or the most bits a vector may have is fewer than none.</exception>
    public Kernel(KernelOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!Enum.IsDefined(options.ArithmeticAccuracy))
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.ArithmeticAccuracy, "The level of accuracy is none there is.");
        }

        if (options.MaxVectorBitWidth < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.MaxVectorBitWidth, "The most bits a vector may have is no fewer than none.");
        }

        Options = options;
    }

    /// <summary>Gets what the kernel works by.</summary>
    public KernelOptions Options { get; }

    /// <summary>Plans a product of two matrices of the sizes given: which routine takes it, in which order of each sum and in which vectors, and how much workspace it wants.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <returns>The plan, which <see cref="MultiplyMatrices{T}(MatrixProductPlan, T*, long, T*, long, T*, long, long, long, byte*)"/> carries out.</returns>
    public MatrixProductPlan PlanMultiplyMatrices<T>(long rows, long columns, long shared)
        where T : unmanaged, INumber<T> =>
        MatrixProduct.PlanMultiplyMatrices<T>(Options, rows, columns, shared);

    /// <summary>Gives how many bytes of workspace a plan wants for a product whose matrices' rows may lie apart.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="plan">The plan, made for these sizes.</param>
    /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next.</param>
    /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <returns>The bytes; the plan's own where every row lies beside the next.</returns>
    public static long GetWorkspaceBytes<T>(MatrixProductPlan plan, long leftRowStride, long rightRowStride, long rows, long columns, long shared)
        where T : unmanaged, INumber<T> =>
        MatrixProduct.GetWorkspaceBytes<T>(plan, leftRowStride, rightRowStride, rows, columns, shared);

    /// <summary>Gives the product of two matrices as planned, each matrix's rows lying one after another.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="plan">The plan, made for these sizes.</param>
    /// <param name="left">The first element of the first matrix.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <param name="workspace">Memory of the bytes the plan asks for, on a line of the cache; nothing where it asks for none.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void MultiplyMatrices<T>(MatrixProductPlan plan, T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, byte* workspace)
        where T : unmanaged, INumber<T> =>
        MatrixProduct.MultiplyMatrices(plan, left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, workspace);

    /// <summary>Gives the product of two matrices as planned, where the rows of either may lie apart, or backwards.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="plan">The plan, made for these sizes.</param>
    /// <param name="left">The first element of the first matrix.</param>
    /// <param name="leftRowStride">How many elements lie from one row of the first matrix to the next.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix.</param>
    /// <param name="rightRowStride">How many elements lie from one row of the second matrix to the next.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <param name="workspace">Memory of as many bytes as <see cref="GetWorkspaceBytes{T}"/> gives, on a line of the cache; nothing where that is none.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void MultiplyMatrices<T>(MatrixProductPlan plan, T* left, long leftRowStride, long leftColumnStride, T* right, long rightRowStride, long rightColumnStride, T* product, long rows, long columns, long shared, byte* workspace)
        where T : unmanaged, INumber<T> =>
        MatrixProduct.MultiplyMatrices(plan, left, leftRowStride, leftColumnStride, right, rightRowStride, rightColumnStride, product, rows, columns, shared, workspace);
}
