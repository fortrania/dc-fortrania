// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Numerics;

namespace Fortrania.Runtime;

/// <summary>
/// The runtime's kernel: its routines that work over many elements at
/// once, behind <see cref="Fortran"/>, the core of the runtime that
/// generated code calls. Each routine here dispatches: it chooses the
/// arithmetic and the backend and calls that backend's routine; the
/// backends are the nested classes, <see cref="Simd"/> and
/// <see cref="Scalar"/>, with a file for each family of routines, and the
/// arithmetic is a type argument of theirs. Not a kernel of SPICE's, which
/// is a file of data.
/// </summary>
/// <remarks>
/// The arithmetic says which bits a routine gives, and is the program's to
/// choose; the backend says what works them out, and is the platform's, by
/// the vectors it has and uses. Every backend gives an arithmetic's bits,
/// which the tests hold <see cref="Simd"/> to, against <see cref="Scalar"/>.
/// Strict arithmetic, the default, gives the textbook's bits, every
/// operation rounded where the program writes it and every sum taken in
/// the definition's order; fused arithmetic, which the process chooses by
/// <see cref="FortranArithmetic"/>, rounds a product and its sum once.
/// <c>docs/planned/optimization.md</c> has both kinds of arithmetic and
/// the rule between them. A routine takes addresses and lengths, holds
/// nothing, and knows no context.
/// </remarks>
internal static unsafe partial class FortranKernel
{
    /// <summary>Gives the product of two matrices, as <c>MATMUL</c> does: each element the sum of the products along the dimension the two share, from nothing, in order.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="left">The first element of the first matrix, whose rows lie one after another.</param>
    /// <param name="leftColumnStride">How many elements lie from one column of the first matrix to the next.</param>
    /// <param name="right">The first element of the second matrix, whose rows lie one after another.</param>
    /// <param name="rightColumnStride">How many elements lie from one column of the second matrix to the next.</param>
    /// <param name="product">The first element of the product, whose elements lie one after another, column after column; it shares no storage with either matrix.</param>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    public static void MultiplyMatrices<T>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared)
        where T : unmanaged, INumber<T>
    {
        // Read once as the routine is entered, so its loops never see the
        // switch; integers have nothing to fuse, and keep to the strict.
        if (FortranArithmetic.IsFused && (typeof(T) == typeof(double) || typeof(T) == typeof(float)))
        {
            MultiplyMatrices<T, FusedArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, ChooseBuiltOrder(shared));
        }
        else
        {
            MultiplyMatrices<T, StrictArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
        }
    }

    // The backend, chosen by the vectors the platform has, under the
    // arithmetic chosen.
    private static void MultiplyMatrices<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared)
        where T : unmanaged, INumber<T>
        where TArithmetic : struct, IFortranArithmetic<T>
    {
        if (Vector.IsHardwareAccelerated && Vector<T>.IsSupported)
        {
            Simd.MultiplyMatrices<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
        }
        else
        {
            Scalar.MultiplyMatrices<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
        }
    }

    // The backend for a sum taken in an order: the platform's vectors
    // where it has them; one element at a time otherwise, by the order's
    // definition, which gives the same bits.
    private static void MultiplyMatrices<T, TArithmetic>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared, SummationOrder order)
        where T : unmanaged, INumber<T>
        where TArithmetic : struct, IFortranArithmetic<T>
    {
        if (Vector.IsHardwareAccelerated && Vector<T>.IsSupported)
        {
            Simd.MultiplyMatrices<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order);
        }
        else
        {
            Scalar.MultiplyMatrices<T, TArithmetic>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared, order);
        }
    }

    // The order the process's level takes a sum of this length in, as far
    // as it is built: compensation is to come, so the blocks are added
    // one after another at every level, and the level that keeps every
    // error takes the order of the one below it.
    private static SummationOrder ChooseBuiltOrder(long shared)
    {
        var length = (int)Math.Min(shared, int.MaxValue);
        var accuracy = FortranArithmetic.Accuracy == FusedArithmeticAccuracy.Highest ? FusedArithmeticAccuracy.Higher : FortranArithmetic.Accuracy;
        return SummationOrder.Choose(accuracy, length) with { CompensationBlockCount = 0 };
    }

    /// <summary>
    /// The backend of the platform's vectors: vectors of 512 bits where the
    /// platform uses them, then <see cref="Vector{T}"/> of the width it
    /// chooses, then single elements, each element of a result in the
    /// order <see cref="Scalar"/> gives it.
    /// </summary>
    /// <remarks>
    /// Taken where the platform has vectors. A routine here runs without
    /// them too, slowly, as the platform carries out its vectors' operations
    /// one element at a time, which is what lets the tests hold it to
    /// <see cref="Scalar"/> on any machine.
    /// </remarks>
    internal static partial class Simd;

    /// <summary>
    /// The scalar backend: each result one element at a time, as the textbook
    /// has it, and so the definition of what an arithmetic gives. A processor
    /// without vectors runs it, and the tests hold the other backends to it.
    /// </summary>
    internal static partial class Scalar;
}
