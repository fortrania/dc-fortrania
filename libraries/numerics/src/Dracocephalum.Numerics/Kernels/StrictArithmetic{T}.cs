// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace Dracocephalum.Numerics.Kernels;

/// <summary>
/// Strict arithmetic: the textbook's bits, every operation
/// rounded where the program writes it, so a product and a sum are two
/// roundings and never one.
/// </summary>
/// <typeparam name="T">The type of an element.</typeparam>
internal readonly struct StrictArithmetic<T> : IKernelArithmetic<T>
    where T : unmanaged, INumber<T>
{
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
    public static Vector128<T> MultiplyAdd(Vector128<T> left, Vector128<T> right, Vector128<T> addend) => addend + (left * right);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector256<T> MultiplyAdd(Vector256<T> left, Vector256<T> right, Vector256<T> addend) => addend + (left * right);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<T> MultiplyAdd(Vector512<T> left, Vector512<T> right, Vector512<T> addend) => addend + (left * right);
}
