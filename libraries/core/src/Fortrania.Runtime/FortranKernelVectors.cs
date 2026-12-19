// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

namespace Fortrania.Runtime;

/// <summary>
/// Which vectors the kernel's routines work in: the widest the processor
/// has, by default, or those the platform prefers.
/// </summary>
/// <remarks>
/// The platform prefers vectors of 256 bits on processors that slow
/// their clock a little under those of 512, and says so by
/// <c>Vector512.IsHardwareAccelerated</c>; it compiles code that asks for
/// 512 all the same, and a product of matrices was twice as fast by them
/// on such a processor, as the libraries of linear algebra and the
/// reference compiler's own take it there unasked. So the kernel asks the
/// processor and not the preference. A host that wants the preference
/// kept says so: the application's setting <c>Fortrania.KernelVectors</c>,
/// and where that is unset the environment variable
/// <c>FORTRANIA_KernelVectors</c>, <c>Widest</c> or <c>Preferred</c>, read
/// once. It changes speed and never a bit.
/// <c>docs/design/optimization.md</c> has the measurement.
/// </remarks>
internal static class FortranKernelVectors
{
    /// <summary>The name of the application's setting.</summary>
    internal const string SettingName = "Fortrania.KernelVectors";

    /// <summary>The name of the environment variable, spelled exactly.</summary>
    internal const string EnvironmentVariableName = "FORTRANIA_KernelVectors";

    /// <summary>Gets a value indicating whether the kernel keeps to the vectors the platform prefers.</summary>
    internal static bool IsPreferredOnly { get; } = ShouldKeepToPreferred(
        AppContext.GetData(SettingName) as string,
        Environment.GetEnvironmentVariable(EnvironmentVariableName));

    /// <summary>Gets a value indicating whether the kernel takes vectors of 512 bits: the platform uses them of itself, or the processor has them and the kernel is not held to the preference.</summary>
    /// <typeparam name="T">The type of an element.</typeparam>
    /// <returns>Whether the routines that have a form for vectors of 512 bits take it.</returns>
    internal static bool HasWide<T>() =>
        Vector512<T>.IsSupported && (Vector512.IsHardwareAccelerated || (!IsPreferredOnly && Avx512F.IsSupported));

    /// <summary>Decides from what the application and the environment say.</summary>
    /// <param name="configured">The application's setting, or nothing where it has none.</param>
    /// <param name="environment">The environment variable's value, or nothing where it is unset.</param>
    /// <returns>Whether the one that says, the setting first, says <c>Preferred</c>; the widest where neither says.</returns>
    /// <exception cref="InvalidOperationException">The one that says names neither.</exception>
    internal static bool ShouldKeepToPreferred(string? configured, string? environment)
    {
        var (name, source) = string.IsNullOrEmpty(configured) ? (environment, EnvironmentVariableName) : (configured, SettingName);
        if (string.IsNullOrEmpty(name) || string.Equals(name, "Widest", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(name, "Preferred", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        throw new InvalidOperationException($"{source} is '{name}', which is neither Widest nor Preferred.");
    }
}
