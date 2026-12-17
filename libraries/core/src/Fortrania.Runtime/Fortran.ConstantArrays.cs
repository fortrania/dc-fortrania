// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Fortrania.Runtime;

/// <content>
/// The elements of a named constant that is an array of numbers, which a
/// translation gives as a span of constants. The compiler keeps such a
/// span's numbers in the assembly's image, and the runtime gives them from
/// there, or, on a machine that keeps the most significant byte first,
/// from a copy in that order it makes once and never moves: a method takes
/// their address as it does a character constant's.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary>Gives the address of the first element of a named constant that is an array of integers or logicals.</summary>
    /// <param name="constant">A property's span of constant numbers, which the compiler gives from the image, and nothing else.</param>
    /// <returns>The address of the first element.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int* AddrOf(ReadOnlySpan<int> constant) =>
        (int*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(constant));

    /// <summary>Gives the address of the first number of a named constant that is an array of reals or of complex values.</summary>
    /// <param name="constant">A property's span of constant numbers, which the compiler gives from the image, and nothing else.</param>
    /// <returns>The address of the first number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static float* AddrOf(ReadOnlySpan<float> constant) =>
        (float*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(constant));

    /// <summary>Gives the address of the first number of a named constant that is an array of double precision or double complex values.</summary>
    /// <param name="constant">A property's span of constant numbers, which the compiler gives from the image, and nothing else.</param>
    /// <returns>The address of the first number.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static double* AddrOf(ReadOnlySpan<double> constant) =>
        (double*)Unsafe.AsPointer(ref MemoryMarshal.GetReference(constant));
}
