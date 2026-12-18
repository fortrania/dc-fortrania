// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace Fortrania.Runtime;

/// <summary>
/// Strict arithmetic: the textbook's bits, every operation
/// rounded where the program writes it, so a product and a sum are two
/// roundings and never one.
/// </summary>
/// <typeparam name="T">The type of an element.</typeparam>
internal readonly struct StrictArithmetic<T> : IFortranArithmetic<T>
    where T : unmanaged, INumber<T>
{
    /// <inheritdoc/>
    public static bool HasPartialSums => false;

    // The addend is the sum's first operand, as in the loops the lowering
    // writes: an addition gives the same value either way, but where both
    // operands are not a number, which of the two comes out may follow
    // their order.

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static T MultiplyAdd(T left, T right, T addend) => addend + (left * right);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector<T> MultiplyAdd(Vector<T> left, Vector<T> right, Vector<T> addend) => addend + (left * right);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<T> MultiplyAdd(Vector512<T> left, Vector512<T> right, Vector512<T> addend) => addend + (left * right);
}
