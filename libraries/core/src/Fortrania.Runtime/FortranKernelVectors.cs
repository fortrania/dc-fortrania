// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Globalization;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Fortrania.Runtime;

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
/// processor and not the preference. A host that wants narrower says so:
/// the application's setting <c>Fortrania.KernelMaxVectorBitWidth</c>, and
/// where that is unset the environment variable
/// <c>FORTRANIA_KernelMaxVectorBitWidth</c>, read once. It changes speed
/// and never a bit, and is how a path of the kernel is tried on a machine
/// that would not take it. <c>docs/design/optimization.md</c> has the
/// measurement.
/// </remarks>
internal static class FortranKernelVectors
{
    /// <summary>The name of the application's setting.</summary>
    internal const string SettingName = "Fortrania.KernelMaxVectorBitWidth";

    /// <summary>The name of the environment variable, spelled exactly.</summary>
    internal const string EnvironmentVariableName = "FORTRANIA_KernelMaxVectorBitWidth";

    // The narrowest vector there is: below it the kernel works one
    // element at a time.
    private const int NarrowestVector = 128;

    /// <summary>Gets the most bits a vector of the kernel's may have: every width the processor has, where no host said less.</summary>
    internal static int MaxBitWidth { get; } = ChooseMaxBitWidth(
        AppContext.GetData(SettingName) as string,
        Environment.GetEnvironmentVariable(EnvironmentVariableName),
        Vector<byte>.Count * 8);

    /// <summary>Gets a value indicating whether the kernel takes vectors of 512 bits: the processor has them, or the platform uses them of itself, and no host said narrower.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <returns>Whether the routines that have a form for vectors of 512 bits take it.</returns>
    internal static bool HasWide<T>() =>
        MaxBitWidth >= 512 && Vector512<T>.IsSupported && (Vector512.IsHardwareAccelerated || Avx512F.IsSupported);

    /// <summary>Gets a value indicating whether the kernel takes vectors at all, or works one element at a time.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <returns>Whether the platform has vectors of the type and no host said narrower than any vector is.</returns>
    internal static bool HasAny<T>() =>
        MaxBitWidth >= NarrowestVector && Vector.IsHardwareAccelerated && Vector<T>.IsSupported;

    /// <summary>Decides the most bits a vector may have from what the application and the environment say.</summary>
    /// <param name="configured">The application's setting, or nothing where it has none.</param>
    /// <param name="environment">The environment variable's value, or nothing where it is unset.</param>
    /// <param name="platformBitWidth">The bits of the vectors whose width is the platform's to choose, which the kernel's narrower routines are written in.</param>
    /// <returns>
    /// What the one that says gives, the setting first, as a whole number
    /// of bits; every width, as the largest number there is, where neither
    /// says or the one that says gives nothing or zero, so that whoever
    /// asks compares one number and never asks whether one was given.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The one that says gives no whole number of bits; or gives a width
    /// from the narrowest vector up but below the platform's own, which
    /// the kernel has no routine for yet. Below the narrowest vector is
    /// taken: one element at a time.
    /// </exception>
    internal static int ChooseMaxBitWidth(string? configured, string? environment, int platformBitWidth)
    {
        var (text, source) = string.IsNullOrEmpty(configured) ? (environment, EnvironmentVariableName) : (configured, SettingName);
        if (string.IsNullOrEmpty(text))
        {
            return int.MaxValue;
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var bits))
        {
            throw new InvalidOperationException($"{source} is '{text}', which is no whole number of bits.");
        }

        if (bits == 0)
        {
            return int.MaxValue;
        }

        if (bits >= NarrowestVector && bits < platformBitWidth)
        {
            throw new InvalidOperationException(
                $"{source} is {bits}, narrower than the platform's vectors of {platformBitWidth} bits, which the kernel has no routines for yet. Give {platformBitWidth} or more, or less than {NarrowestVector} for one element at a time.");
        }

        return bits;
    }
}
