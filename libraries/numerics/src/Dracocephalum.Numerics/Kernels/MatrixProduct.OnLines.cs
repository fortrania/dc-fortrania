// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace Dracocephalum.Numerics.Kernels;

/// <content>
/// The first matrix of a product that is read where it lies, copied once
/// so that its columns start on lines of the cache.
/// </content>
/// <remarks>
/// <para>
/// A vector of 512 bits is a line of the cache. Where the rows of a
/// matrix are no whole number of vectors, every column after the first
/// starts within a line, and every vector read of it is of two: a
/// product of 73 by 80 by 80 took 0.69 of its time in fused arithmetic
/// with the same rows laid 80 apart, and 100 a side 0.82. The routines
/// that pack copy the matrix whatever is done, and are not touched by
/// this; those that read it where it lies are given a copy where the
/// plan allows one and the matrix is not on lines as it is. Copying moves
/// values and changes no bit.
/// </para>
/// <para>
/// The copy is no cheap pass, and what it costs moves with the machine:
/// it goes through the second cache, and took two and a half times as
/// long at some moments as at others on the machine measured, which
/// the arithmetic did not. So it is planned only where a product has
/// many columns to spread it over, a matrix of twice the first cache,
/// and columns of eight lines: there it gained at nine shapes in ten,
/// and lost a twentieth at the worst.
/// </para>
/// <para>
/// And only where the plan's vectors are of 512 bits, each a whole line,
/// so that every one read off the lines is of two. On hosted machines a
/// product off the lines took 0.70 to 0.82 of its time on them on another
/// processor of Intel's with such vectors; on two of AMD's, with vectors
/// of 256 bits, 0.93 and more; and on two of Arm's, with vectors of 128,
/// the same. There the copy gained nothing and cost one to four parts
/// in a hundred.
/// </para>
/// </remarks>
internal static unsafe partial class MatrixProduct
{
    // The bytes of a line of the cache, which a column is to start on.
    private const int LineBytes = 64;

    // The bytes of the first matrix from which a copy pays: twice what
    // the first cache holds. A matrix that fits that cache is read from
    // it line by line whichever way it lies, and gained under a
    // twentieth; and between once and twice, over some 170 shapes, the
    // copy took a quarter longer in one of ten and up to half as long
    // again, where from twice on the worst of 300 was a twentieth.
    private const long FewestBytesForACopy = 2 * 32 * 1024;

    // The fewest columns of the product for a copy to pay, in strict
    // arithmetic and in fused. The copy is one pass over the first
    // matrix against as many as the product has columns, and it is no
    // cheap pass: what it writes goes through the second cache, 6 to 17
    // cycles a line on the machine measured, where a vector multiplied
    // and added takes half of one. Strict arithmetic gains less of the
    // lines, a tenth where fused gains a fifth to a third, so it wants
    // more columns to gain at all. With fewer the copy cost up to a fifth.
    internal const long FewestColumnsForACopy = 128;
    internal const long FewestColumnsForAFusedCopy = 96;

    // The fewest bytes of a column of the first matrix for a copy to pay:
    // eight lines of the cache. Of shorter columns each is a few vectors
    // and a last one that ends where it does: at four lines the copy took
    // up to three times the product's time, and at six a fifth more.
    private const long FewestColumnBytesForACopy = 8 * LineBytes;

    /// <summary>Gives how many bytes of workspace a product read where it lies may copy its first matrix into, or none where a copy would not pay.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="rows">How many rows the first matrix and the product have.</param>
    /// <param name="columns">How many columns the second matrix and the product have.</param>
    /// <param name="shared">How many columns the first matrix has, and rows the second.</param>
    /// <param name="fewestColumns">The fewest columns of the product for a copy to pay in the arithmetic planned for.</param>
    /// <param name="vectors">The vectors the plan takes: a copy is planned for those of 512 bits alone.</param>
    /// <returns>The bytes, a whole number of lines of the cache.</returns>
    internal static long GetOnLinesWorkspaceBytes<T>(long rows, long columns, long shared, long fewestColumns, MicroKernelShape.VectorKind vectors)
        where T : unmanaged =>
        vectors == MicroKernelShape.VectorKind.Bits512 && columns >= fewestColumns && rows * sizeof(T) >= FewestColumnBytesForACopy && rows * shared * sizeof(T) >= FewestBytesForACopy
            ? GetRowsOnLines<T>(rows) * shared * sizeof(T)
            : 0;

    /// <summary>Gives the first matrix of a product with its columns on lines of the cache: the matrix itself where they are, or the plan allows no copy, and a copy in the workspace otherwise.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="plan">The plan, whose workspace is the copy's where it asks for any.</param>
    /// <param name="left">The first element of the first matrix.</param>
    /// <param name="leftColumnStride">How many elements lie from one column to the next; the copy's on return, where one was made.</param>
    /// <param name="rows">How many rows the matrix has.</param>
    /// <param name="shared">How many columns it has.</param>
    /// <param name="workspace">The plan's workspace, on a line of the cache.</param>
    /// <returns>The first element of the matrix to read.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static T* PlaceOnLines<T>(in MatrixProductPlan plan, T* left, ref long leftColumnStride, long rows, long shared, byte* workspace)
        where T : unmanaged, INumber<T>
    {
        // A step below zero is a section read backwards, which is left
        // as it is: nothing that reads in place is given one today.
        if (plan.WorkspaceBytes == 0 || leftColumnStride < rows || (((nuint)left | (nuint)(leftColumnStride * sizeof(T))) & (LineBytes - 1)) == 0)
        {
            return left;
        }

        return CopyOntoLines(left, ref leftColumnStride, rows, shared, workspace, plan.Vectors);
    }

    // The rows a column of the copy is given: the next whole number of
    // lines of the cache.
    private static long GetRowsOnLines<T>(long rows)
        where T : unmanaged
    {
        var toALine = LineBytes / sizeof(T);
        return (rows + toALine - 1) / toALine * toALine;
    }

    // The copy, a column after another, in vectors of 256 bits where the
    // plan has them: the platform's own copy, called for each column,
    // took a third as long as a product of 17 columns. Wider ones gain
    // nothing, as what bounds a copy is the cache it goes through. A column's
    // last vector is the one that ends where the column does, so nothing
    // past the matrix is read. The rows past the matrix's own in each
    // column of the copy are whatever the workspace held: no routine
    // reads them.
    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.AggressiveOptimization)]
    private static T* CopyOntoLines<T>(T* left, ref long leftColumnStride, long rows, long shared, byte* workspace, MicroKernelShape.VectorKind vectors)
        where T : unmanaged
    {
        var copy = (T*)workspace;
        var stride = GetRowsOnLines<T>(rows);
        var bytes = rows * sizeof(T);
        for (long column = 0; column < shared; column++)
        {
            var from = (byte*)(left + (column * leftColumnStride));
            var to = (byte*)(copy + (column * stride));
            if (vectors >= MicroKernelShape.VectorKind.Bits256 && Vector256.IsHardwareAccelerated && bytes >= Vector256<byte>.Count)
            {
                long at = 0;
                for (; at + Vector256<byte>.Count <= bytes; at += Vector256<byte>.Count)
                {
                    Vector256.Load(from + at).Store(to + at);
                }

                Vector256.Load(from + bytes - Vector256<byte>.Count).Store(to + bytes - Vector256<byte>.Count);
            }
            else
            {
                Buffer.MemoryCopy(from, to, bytes, bytes);
            }
        }

        leftColumnStride = stride;
        return copy;
    }
}
