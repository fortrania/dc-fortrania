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
/// The vectors of 512 bits, for the loops of the kernel written once for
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
internal readonly unsafe struct KernelVector512<T> : IKernelVector<Vector512<T>, T>
    where T : unmanaged, INumber<T>
{
    /// <inheritdoc/>
    public static int Count => Vector512<T>.Count;

    /// <inheritdoc/>
    public static bool HasMasks
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => Avx512F.IsSupported && (typeof(T) == typeof(double) || typeof(T) == typeof(float) || typeof(T) == typeof(long) || typeof(T) == typeof(int));
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<T> Load(T* at) => Vector512.Load(at);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Store(Vector512<T> value, T* at) => value.Store(at);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<T> Create(T value) => Vector512.Create(value);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<T> Add(Vector512<T> left, Vector512<T> right) => left + right;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<T> MultiplyAdd<TArithmetic>(Vector512<T> left, Vector512<T> right, Vector512<T> addend)
        where TArithmetic : struct, IKernelArithmetic<T> =>
        TArithmetic.MultiplyAdd(left, right, addend);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<T> CreateMask(long count) =>
        Vector512.LessThan(Vector512<T>.Indices, Vector512.Create(T.CreateTruncating(count)));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<T> LoadFirst(T* at, Vector512<T> mask)
    {
        if (typeof(T) == typeof(double))
        {
            return Avx512F.MaskLoad((double*)at, mask.As<T, double>(), Vector512<double>.Zero).As<double, T>();
        }

        if (typeof(T) == typeof(float))
        {
            return Avx512F.MaskLoad((float*)at, mask.As<T, float>(), Vector512<float>.Zero).As<float, T>();
        }

        if (typeof(T) == typeof(long))
        {
            return Avx512F.MaskLoad((long*)at, mask.As<T, long>(), Vector512<long>.Zero).As<long, T>();
        }

        if (typeof(T) == typeof(int))
        {
            return Avx512F.MaskLoad((int*)at, mask.As<T, int>(), Vector512<int>.Zero).As<int, T>();
        }

        throw new NotSupportedException();
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void StoreFirst(Vector512<T> value, T* at, Vector512<T> mask)
    {
        if (typeof(T) == typeof(double))
        {
            Avx512F.MaskStore((double*)at, mask.As<T, double>(), value.As<T, double>());
        }
        else if (typeof(T) == typeof(float))
        {
            Avx512F.MaskStore((float*)at, mask.As<T, float>(), value.As<T, float>());
        }
        else if (typeof(T) == typeof(long))
        {
            Avx512F.MaskStore((long*)at, mask.As<T, long>(), value.As<T, long>());
        }
        else if (typeof(T) == typeof(int))
        {
            Avx512F.MaskStore((int*)at, mask.As<T, int>(), value.As<T, int>());
        }
        else
        {
            throw new NotSupportedException();
        }
    }
}
