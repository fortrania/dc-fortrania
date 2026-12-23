// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System.Numerics;

namespace Dracocephalum.Numerics.Kernels;

/// <summary>
/// The vectors of one width, as a loop of the kernel's uses them: a loop
/// written once takes its width as a type argument constrained to a
/// structure, as it takes its arithmetic, so the platform's compiler
/// builds it once for each width with these operations in line.
/// </summary>
/// <typeparam name="TVector">The vector, of elements <typeparamref name="T"/>.</typeparam>
/// <typeparam name="T">The type of an element.</typeparam>
/// <remarks>
/// The platform's vectors of each width have the same operations by other
/// names and share no interface a program may use, which is why the
/// micro-kernels are written out for each by a generator; this serves the
/// loops that are no micro-kernel. No operation here changes a bit: each
/// element of a vector is worked on alone.
/// </remarks>
internal unsafe interface IKernelVector<TVector, T>
    where TVector : unmanaged
    where T : unmanaged, INumber<T>
{
    /// <summary>Gets how many elements a vector holds.</summary>
    static abstract int Count { get; }

    /// <summary>
    /// Gets a value indicating whether the processor reads and stores the
    /// first elements of a vector alone, for this type of element: the
    /// rows that fill no vector are then taken as a vector all the same,
    /// with nothing read or stored past them.
    /// </summary>
    static abstract bool HasMasks { get; }

    /// <summary>Reads a vector.</summary>
    /// <param name="at">Where its first element lies.</param>
    /// <returns>The vector.</returns>
    static abstract TVector Load(T* at);

    /// <summary>Stores a vector.</summary>
    /// <param name="value">The vector.</param>
    /// <param name="at">Where its first element goes.</param>
    static abstract void Store(TVector value, T* at);

    /// <summary>Makes a vector of one value in every element.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The vector.</returns>
    static abstract TVector Create(T value);

    /// <summary>Adds two vectors, element by element.</summary>
    /// <param name="left">The first.</param>
    /// <param name="right">The second.</param>
    /// <returns>The sums.</returns>
    static abstract TVector Add(TVector left, TVector right);

    /// <summary>Gives the sum of the addend and the product of the other two, element by element, in an arithmetic.</summary>
    /// <typeparam name="TArithmetic">The arithmetic each product and sum is taken in.</typeparam>
    /// <param name="left">The first factors.</param>
    /// <param name="right">The second factors.</param>
    /// <param name="addend">What the products are added to.</param>
    /// <returns>The sums, each rounded as the arithmetic rounds it.</returns>
    static abstract TVector MultiplyAdd<TArithmetic>(TVector left, TVector right, TVector addend)
        where TArithmetic : struct, IKernelArithmetic<T>;

    /// <summary>Makes the mask of a vector's first elements; only where <see cref="HasMasks"/>.</summary>
    /// <param name="count">How many, fewer than a vector holds.</param>
    /// <returns>The mask, which <see cref="LoadFirst"/> and <see cref="StoreFirst"/> take.</returns>
    static abstract TVector CreateMask(long count);

    /// <summary>Reads the first elements of a vector, the rest nothing, and touches no memory past them; only where <see cref="HasMasks"/>.</summary>
    /// <param name="at">Where the first element lies.</param>
    /// <param name="mask">The mask of how many.</param>
    /// <returns>The vector.</returns>
    static abstract TVector LoadFirst(T* at, TVector mask);

    /// <summary>Stores the first elements of a vector, and touches no memory past them; only where <see cref="HasMasks"/>.</summary>
    /// <param name="value">The vector.</param>
    /// <param name="at">Where the first element goes.</param>
    /// <param name="mask">The mask of how many.</param>
    static abstract void StoreFirst(TVector value, T* at, TVector mask);
}
