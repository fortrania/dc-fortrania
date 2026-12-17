// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Numerics;

namespace Fortrania.Runtime;

/// <summary>
/// The kernel: the routines of the runtime that work over many elements at
/// once. Each routine here is an entry, which chooses the tier and the path
/// and calls the routine of that path; the paths are the nested classes,
/// <see cref="Simd"/> and <see cref="Plain"/>, with a file for each family
/// of routines, and the tier is a type argument of theirs.
/// </summary>
/// <remarks>
/// The tier says which bits a routine gives, and is the program's to choose;
/// the path says how the processor works them out, and is the platform's,
/// by the vectors it has and uses. Every path gives a tier's bits, which
/// the tests hold <see cref="Simd"/> to, against <see cref="Plain"/>.
/// Only the standard tier is built: the textbook's bits, every operation
/// rounded where the program writes it and every sum taken in the
/// definition's order. <c>docs/planned/optimization.md</c> has the tiers
/// and how a program is to choose one. A routine takes addresses and
/// lengths, holds nothing, and knows no context.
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
        if (Vector.IsHardwareAccelerated && Vector<T>.IsSupported)
        {
            Simd.MultiplyMatrices<T, StandardArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
        }
        else
        {
            Plain.MultiplyMatrices<T, StandardArithmetic<T>>(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
        }
    }

    /// <summary>
    /// The path of the platform's vectors: vectors of 512 bits where the
    /// platform uses them, then <see cref="Vector{T}"/> of the width it
    /// chooses, then single elements, each element of a result in the
    /// order <see cref="Plain"/> gives it.
    /// </summary>
    /// <remarks>
    /// Taken where the platform has vectors. A routine here runs without
    /// them too, slowly, as the platform carries out its vectors' operations
    /// one element at a time, which is what lets the tests hold it to
    /// <see cref="Plain"/> on any machine.
    /// </remarks>
    internal static partial class Simd;

    /// <summary>
    /// The plain path: each result one element at a time, as the textbook
    /// has it, and so the definition of what a tier gives. A processor
    /// without vectors runs it, and the tests hold the other paths to it.
    /// </summary>
    internal static partial class Plain;
}
