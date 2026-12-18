// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Diagnostics.CodeAnalysis;

namespace Fortrania.Runtime;

/// <summary>
/// The process's arithmetic: whether the kernel's routines take fused
/// arithmetic, <see cref="FusedArithmetic{T}"/>, or strict,
/// <see cref="StrictArithmetic{T}"/>, which is the default.
/// </summary>
/// <remarks>
/// Read once, the first time it is asked, so that a process never mixes
/// the two: the application's setting <c>Fortrania.EnableFusedArithmetic</c>
/// in its <c>runtimeconfig.json</c>, which a project file writes with a
/// <c>RuntimeHostConfigurationOption</c> item, and where that is unset the
/// environment variable <c>FORTRANIA_EnableFusedArithmetic</c>. Kept in a
/// class of its own, with nothing else to set up, so that it is read early
/// and cheaply; the platform's compiler takes the value for a constant in
/// the code it recompiles with full optimization.
/// <c>docs/planned/optimization.md</c> has why it is the process's.
/// </remarks>
internal static class FortranArithmetic
{
    /// <summary>The name of the application's setting.</summary>
    internal const string SwitchName = "Fortrania.EnableFusedArithmetic";

    /// <summary>The name of the environment variable, spelled exactly, since some systems tell its cases apart.</summary>
    internal const string EnvironmentVariableName = "FORTRANIA_EnableFusedArithmetic";

    /// <summary>Gets a value indicating whether the kernel's routines take fused arithmetic.</summary>
    /// <remarks>
    /// A feature switch of the platform's, so that a build trimmed or
    /// compiled ahead of time with the setting fixed leaves the other
    /// arithmetic out.
    /// </remarks>
    [FeatureSwitchDefinition(SwitchName)]
    internal static bool IsFused { get; } = ShouldFuse(
        AppContext.TryGetSwitch(SwitchName, out var configured) ? configured : null,
        Environment.GetEnvironmentVariable(EnvironmentVariableName));

    /// <summary>Decides the arithmetic from what the application and the environment say.</summary>
    /// <param name="configured">The application's setting, or nothing where it has none.</param>
    /// <param name="environment">The environment variable's value, or nothing where it is unset.</param>
    /// <returns>
    /// The application's setting where it has one; otherwise whether the
    /// variable is <c>1</c> or <c>true</c>, in any case, as the platform
    /// reads its own switches; strict arithmetic for anything else.
    /// </returns>
    internal static bool ShouldFuse(bool? configured, string? environment) =>
        configured ?? (environment == "1" || string.Equals(environment, "true", StringComparison.OrdinalIgnoreCase));
}
