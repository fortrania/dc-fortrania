// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

namespace Dracocephalum.Numerics.Kernels;

/// <summary>
/// Which vectors the kernel's routines work in: the widest the processor
/// has, unless a host says none wider than so many bits.
/// </summary>
/// <remarks>
/// The platform prefers vectors of 256 bits on processors that slow
/// their clock a little under those of 512, and says so by
/// <c>Vector512.IsHardwareAccelerated</c>; it compiles code that asks for
/// 512 all the same, and a product of matrices was twice as fast by them
/// on such a processor, as the libraries of linear algebra and the
/// reference compiler's own take it there unasked. So the kernel asks the
/// processor and not the preference. Whoever plans a routine says the most
/// bits a vector may have, and every question here takes it: nothing of
/// the process is asked. It changes speed and never a bit, and is how a
/// path of the kernel is tried on a machine that would not take it.
/// <c>docs/design/optimization.md</c> has the measurement.
/// </remarks>
internal static class KernelVectors
{
    // The narrowest vector there is: below it the kernel works one
    // element at a time.
    private const int NarrowestVector = 128;

    /// <summary>Gets a value indicating whether the kernel takes vectors of 512 bits: the processor has them, or the platform uses them of itself, and no host said narrower.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="maxBitWidth">The most bits a vector may have, as the kernel's options have it.</param>
    /// <returns>Whether the routines that have a form for vectors of 512 bits take it.</returns>
    internal static bool HasWide<T>(int maxBitWidth) =>
        maxBitWidth >= 512 && Vector512<T>.IsSupported && (Vector512.IsHardwareAccelerated || Avx512F.IsSupported);

    /// <summary>Gets a value indicating whether a routine has 32 registers of vectors to keep its sums in, where others have 16: a processor of the x64 architecture that has the instructions of AVX-512 for its narrower vectors too, and every one of Arm64.</summary>
    internal static bool HasThirtyTwoRegisters => Avx512F.VL.IsSupported || AdvSimd.Arm64.IsSupported;

    /// <summary>Gets a value indicating whether the kernel takes vectors at all, or works one element at a time.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="maxBitWidth">The most bits a vector may have, as the kernel's options have it.</param>
    /// <returns>Whether the platform has vectors of the type and no host said narrower than any vector is.</returns>
    internal static bool HasAny<T>(int maxBitWidth) =>
        maxBitWidth >= NarrowestVector && Vector128.IsHardwareAccelerated && Vector128<T>.IsSupported;

    /// <summary>Chooses the vectors the micro-kernels work in: the widest the processor has that no host said narrower than.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <param name="maxBitWidth">The most bits a vector may have, as the kernel's options have it.</param>
    /// <returns>
    /// The kind; the narrowest where the processor has none, since a routine
    /// of vectors runs without them too, slowly, and whether to take one at
    /// all is <see cref="HasAny{T}"/>'s to say.
    /// </returns>
    internal static MicroKernelShape.VectorKind ChooseKind<T>(int maxBitWidth)
    {
        if (HasWide<T>(maxBitWidth))
        {
            return MicroKernelShape.VectorKind.Bits512;
        }

        return maxBitWidth >= 256 && Vector256.IsHardwareAccelerated && Vector256<T>.IsSupported
            ? MicroKernelShape.VectorKind.Bits256
            : MicroKernelShape.VectorKind.Bits128;
    }
}
