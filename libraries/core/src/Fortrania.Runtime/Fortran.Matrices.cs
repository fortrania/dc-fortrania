// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Numerics;

namespace Fortrania.Runtime;

/// <content>
/// The product of two matrices, as <c>MATMUL</c> gives it, where both lie
/// with their rows one after another: the kernel's, over many elements at
/// once, with the bits of the sums the definition takes. Any other form
/// is translated as loops.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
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
    public static void MultiplyMatrices<T>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared)
        where T : unmanaged, INumber<T> =>
        FortranKernel.MultiplyMatrices(left, leftColumnStride, right, rightColumnStride, product, rows, columns, shared);
}
