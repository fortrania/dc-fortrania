// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Globalization;
using Dracocephalum.Numerics;

namespace Fortrania.Runtime;

/// <summary>
/// What a context's options come to for those they are handed on to: the
/// kernel's settings, from what the options say and, for what they leave
/// unsaid, from the process's settings, read once.
/// </summary>
/// <remarks>
/// The kernel asks the process nothing, and reads no setting and no
/// environment variable: it is made of a <see cref="KernelOptions"/> and
/// plans by it. Everything that is said outside the program is read
/// here, on the runtime's side of that line, and the options stay what
/// was said and nothing more: how carefully the kernel takes its
/// arithmetic, by the application's setting
/// <c>Fortrania.KernelArithmeticAccuracy</c> and where that is unset the
/// environment variable <c>FORTRANIA_KernelArithmeticAccuracy</c>; and
/// the most bits a vector may have, by
/// <c>Fortrania.KernelMaxVectorBitWidth</c> and
/// <c>FORTRANIA_KernelMaxVectorBitWidth</c>. What neither says is the
/// kernel's own to choose.
/// <c>docs/design/optimization.md</c> has the settings.
/// </remarks>
internal static class FortranContextOptionsExtensions
{
    /// <summary>The name of the application's setting of how carefully the kernel takes its arithmetic.</summary>
    internal const string ArithmeticAccuracySettingName = "Fortrania.KernelArithmeticAccuracy";

    /// <summary>The name of the environment variable of the same, spelled exactly, since some systems tell its cases apart.</summary>
    internal const string ArithmeticAccuracyEnvironmentVariableName = "FORTRANIA_KernelArithmeticAccuracy";

    /// <summary>The name of the application's setting of the most bits a vector may have.</summary>
    internal const string MaxVectorBitWidthSettingName = "Fortrania.KernelMaxVectorBitWidth";

    /// <summary>The name of the environment variable of the same, spelled exactly.</summary>
    internal const string MaxVectorBitWidthEnvironmentVariableName = "FORTRANIA_KernelMaxVectorBitWidth";

    /// <summary>Gets the most bits a vector of the kernel's may have in this process: every width the processor has, where no host said less.</summary>
    internal static int MaxVectorBitWidth { get; } = ChooseMaxVectorBitWidth(
        AppContext.GetData(MaxVectorBitWidthSettingName) as string,
        Environment.GetEnvironmentVariable(MaxVectorBitWidthEnvironmentVariableName));

    /// <summary>Gets the level the process names for the kernel's arithmetic, or nothing where it names none.</summary>
    /// <remarks>
    /// Read once, and from the two places the width is. A setting that
    /// names no level stops the first context that is made, so that a
    /// misspelt level is not taken for the kernel's own.
    /// </remarks>
    internal static ArithmeticAccuracy? ArithmeticAccuracy { get; } = ChooseArithmeticAccuracy(
        AppContext.GetData(ArithmeticAccuracySettingName) as string,
        Environment.GetEnvironmentVariable(ArithmeticAccuracyEnvironmentVariableName));

    /// <summary>Gets what the process says, which a context that says nothing works by: the kernel's own choice for what the process leaves unsaid.</summary>
    internal static KernelOptions OfProcess { get; } = new KernelOptions() with
    {
        ArithmeticAccuracy = ArithmeticAccuracy ?? new KernelOptions().ArithmeticAccuracy,
        MaxVectorBitWidth = MaxVectorBitWidth,
    };

    /// <summary>Gives what a context's kernel works by: what its options say, and the process's for what they leave unsaid.</summary>
    /// <param name="options">The context's options for the kernel.</param>
    /// <returns>The kernel's options, which the kernel made of them holds to what a kernel can keep.</returns>
    internal static KernelOptions ToKernelOptions(this FortranContextOptions.KernelOptions options) =>
        OfProcess with
        {
            ArithmeticAccuracy = options.ArithmeticAccuracy ?? OfProcess.ArithmeticAccuracy,
            MaxVectorBitWidth = options.MaxVectorBitWidth ?? OfProcess.MaxVectorBitWidth,
        };

    /// <summary>Decides the level of the kernel's arithmetic from what the application and the environment say.</summary>
    /// <param name="configured">The application's setting, or nothing where it has none.</param>
    /// <param name="environment">The environment variable's value, or nothing where it is unset.</param>
    /// <returns>
    /// The level the application's setting names where it has one;
    /// otherwise the one the variable names; nothing where neither says,
    /// which leaves the choice to the kernel.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The one that says names no level. A level is named, in any case, and
    /// never given by its number: a number would promise that the levels
    /// keep theirs.
    /// </exception>
    internal static ArithmeticAccuracy? ChooseArithmeticAccuracy(string? configured, string? environment)
    {
        // An empty setting is an unset one, as an empty variable is.
        var (name, source) = string.IsNullOrEmpty(configured) ? (environment, ArithmeticAccuracyEnvironmentVariableName) : (configured, ArithmeticAccuracySettingName);
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        // Each name is compared whole: the platform's own parsing of an
        // enum takes a number too, and several names with commas between.
        foreach (var level in Enum.GetValues<ArithmeticAccuracy>())
        {
            if (string.Equals(name, level.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return level;
            }
        }

        throw new InvalidOperationException(
            $"{source} is '{name}', which is no level of accuracy: {string.Join(", ", Enum.GetNames<ArithmeticAccuracy>())}.");
    }

    /// <summary>Decides the most bits a vector may have from what the application and the environment say.</summary>
    /// <param name="configured">The application's setting, or nothing where it has none.</param>
    /// <param name="environment">The environment variable's value, or nothing where it is unset.</param>
    /// <returns>
    /// What the one that says gives, the setting first, as a whole number
    /// of bits; every width, as the largest number there is, where neither
    /// says or the one that says gives nothing, so that whoever asks
    /// compares one number and never asks whether one was given. Zero is
    /// a number as any other: no bits, and so no vector.
    /// </returns>
    /// <exception cref="InvalidOperationException">The one that says gives no whole number of bits.</exception>
    internal static int ChooseMaxVectorBitWidth(string? configured, string? environment)
    {
        var (text, source) = string.IsNullOrEmpty(configured) ? (environment, MaxVectorBitWidthEnvironmentVariableName) : (configured, MaxVectorBitWidthSettingName);
        if (string.IsNullOrEmpty(text))
        {
            return int.MaxValue;
        }

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var bits)
            ? bits
            : throw new InvalidOperationException($"{source} is '{text}', which is no whole number of bits.");
    }
}
