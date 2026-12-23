// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Dracocephalum.Numerics.Kernels;

/// <summary>
/// The vectors of 128 bits, for the loops of the kernel written once for
/// every width: <see cref="IKernelVector{TVector, T}"/>.
/// </summary>
/// <typeparam name="T">The type of an element.</typeparam>
/// <remarks>
/// The first elements of a vector are read and stored alone by the
/// instructions of the x64 architecture that take a mask, for reals of
/// either precision and integers of 32 and of 64 bits; a processor of
/// another architecture takes such rows one element at a time. The tests
/// on the type are of constants for each type the platform's compiler
/// builds this for, so only one branch is left of each.
/// </remarks>
internal readonly unsafe struct KernelVector128<T> : IKernelVector<Vector128<T>, T>
    where T : unmanaged, INumber<T>
{
    /// <inheritdoc/>
    public static int Count => Vector128<T>.Count;

    /// <inheritdoc/>
    public static bool HasMasks
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => (Avx.IsSupported && (typeof(T) == typeof(double) || typeof(T) == typeof(float))) || (Avx2.IsSupported && (typeof(T) == typeof(long) || typeof(T) == typeof(int)));
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector128<T> Load(T* at) => Vector128.Load(at);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Store(Vector128<T> value, T* at) => value.Store(at);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector128<T> Create(T value) => Vector128.Create(value);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector128<T> Add(Vector128<T> left, Vector128<T> right) => left + right;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector128<T> MultiplyAdd<TArithmetic>(Vector128<T> left, Vector128<T> right, Vector128<T> addend)
        where TArithmetic : struct, IKernelArithmetic<T> =>
        TArithmetic.MultiplyAdd(left, right, addend);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector128<T> CreateMask(long count) =>
        Vector128.LessThan(Vector128<T>.Indices, Vector128.Create(T.CreateTruncating(count)));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector128<T> LoadFirst(T* at, Vector128<T> mask)
    {
        if (typeof(T) == typeof(double))
        {
            return Avx.MaskLoad((double*)at, mask.As<T, double>()).As<double, T>();
        }

        if (typeof(T) == typeof(float))
        {
            return Avx.MaskLoad((float*)at, mask.As<T, float>()).As<float, T>();
        }

        if (typeof(T) == typeof(long))
        {
            return Avx2.MaskLoad((long*)at, mask.As<T, long>()).As<long, T>();
        }

        if (typeof(T) == typeof(int))
        {
            return Avx2.MaskLoad((int*)at, mask.As<T, int>()).As<int, T>();
        }

        throw new NotSupportedException();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void StoreFirst(Vector128<T> value, T* at, Vector128<T> mask)
    {
        if (typeof(T) == typeof(double))
        {
            Avx.MaskStore((double*)at, mask.As<T, double>(), value.As<T, double>());
        }
        else if (typeof(T) == typeof(float))
        {
            Avx.MaskStore((float*)at, mask.As<T, float>(), value.As<T, float>());
        }
        else if (typeof(T) == typeof(long))
        {
            Avx2.MaskStore((long*)at, mask.As<T, long>(), value.As<T, long>());
        }
        else if (typeof(T) == typeof(int))
        {
            Avx2.MaskStore((int*)at, mask.As<T, int>(), value.As<T, int>());
        }
        else
        {
            throw new NotSupportedException();
        }
    }
}
