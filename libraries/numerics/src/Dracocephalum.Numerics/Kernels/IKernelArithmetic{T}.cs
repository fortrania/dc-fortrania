// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System.Numerics;
using System.Runtime.Intrinsics;

namespace Dracocephalum.Numerics.Kernels;

/// <summary>
/// An arithmetic: the operations whose rounding it decides, for one value
/// and for vectors of each width the kernel works with. A routine of the
/// kernel takes its arithmetic as a type argument constrained to a
/// structure, so the platform's compiler builds the routine once for each
/// arithmetic and writes these operations in line, with no call and no
/// check left.
/// </summary>
/// <typeparam name="T">The type of an element.</typeparam>
/// <remarks>
/// <c>docs/planned/optimization.md</c> has both kinds of arithmetic and
/// what each guarantees. Every member gives the same bits for one element
/// whichever width it is called at, which is what lets a backend change
/// speed and never a bit.
/// </remarks>
internal interface IKernelArithmetic<T>
    where T : unmanaged, INumber<T>
{
    /// <summary>Gives the sum of the addend and the product of the other two.</summary>
    /// <param name="left">The first factor.</param>
    /// <param name="right">The second factor.</param>
    /// <param name="addend">What the product is added to.</param>
    /// <returns>The sum, rounded as the arithmetic rounds it.</returns>
    static abstract T MultiplyAdd(T left, T right, T addend);

    /// <summary>Gives the sum of the addend and the product of the other two, element by element.</summary>
    /// <param name="left">The first factors.</param>
    /// <param name="right">The second factors.</param>
    /// <param name="addend">What the products are added to.</param>
    /// <returns>The sums, each rounded as the arithmetic rounds it.</returns>
    static abstract Vector<T> MultiplyAdd(Vector<T> left, Vector<T> right, Vector<T> addend);

    /// <summary>Gives the sum of the addend and the product of the other two, element by element.</summary>
    /// <param name="left">The first factors.</param>
    /// <param name="right">The second factors.</param>
    /// <param name="addend">What the products are added to.</param>
    /// <returns>The sums, each rounded as the arithmetic rounds it.</returns>
    static abstract Vector128<T> MultiplyAdd(Vector128<T> left, Vector128<T> right, Vector128<T> addend);

    /// <summary>Gives the sum of the addend and the product of the other two, element by element.</summary>
    /// <param name="left">The first factors.</param>
    /// <param name="right">The second factors.</param>
    /// <param name="addend">What the products are added to.</param>
    /// <returns>The sums, each rounded as the arithmetic rounds it.</returns>
    static abstract Vector256<T> MultiplyAdd(Vector256<T> left, Vector256<T> right, Vector256<T> addend);

    /// <summary>Gives the sum of the addend and the product of the other two, element by element.</summary>
    /// <param name="left">The first factors.</param>
    /// <param name="right">The second factors.</param>
    /// <param name="addend">What the products are added to.</param>
    /// <returns>The sums, each rounded as the arithmetic rounds it.</returns>
    static abstract Vector512<T> MultiplyAdd(Vector512<T> left, Vector512<T> right, Vector512<T> addend);
}
