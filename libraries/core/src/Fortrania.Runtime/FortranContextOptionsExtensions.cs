// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Globalization;

namespace Fortrania.Runtime;

/// <summary>
/// What a context's options come to for those they are handed on to: the
/// kernel's settings, from what the options say and, for what they leave
/// unsaid, from the process's settings, read once.
/// </summary>
/// <remarks>
/// The kernel asks the process nothing, and reads no setting and no
/// environment variable: it is handed a <see cref="FortranKernelSettings"/>
/// and plans by it. Everything that is said outside the program is read
/// here, on the runtime's side of that line, and the options stay what
/// was said and nothing more: whether arithmetic is fused
/// and to which level, <see cref="FortranArithmetic"/>, and the most bits
/// a vector may have, by the application's setting
/// <c>Fortrania.KernelMaxVectorBitWidth</c> and where that is unset the
/// environment variable <c>FORTRANIA_KernelMaxVectorBitWidth</c>.
/// <c>docs/design/optimization.md</c> has the settings.
/// </remarks>
internal static class FortranContextOptionsExtensions
{
    /// <summary>The name of the application's setting of the most bits a vector may have.</summary>
    internal const string MaxVectorBitWidthSettingName = "Fortrania.KernelMaxVectorBitWidth";

    /// <summary>The name of the environment variable of the same, spelled exactly.</summary>
    internal const string MaxVectorBitWidthEnvironmentVariableName = "FORTRANIA_KernelMaxVectorBitWidth";

    /// <summary>Gets the most bits a vector of the kernel's may have in this process: every width the processor has, where no host said less.</summary>
    internal static int MaxVectorBitWidth { get; } = ChooseMaxVectorBitWidth(
        AppContext.GetData(MaxVectorBitWidthSettingName) as string,
        Environment.GetEnvironmentVariable(MaxVectorBitWidthEnvironmentVariableName));

    /// <summary>Gets what the process says, which a context that says nothing works by.</summary>
    internal static FortranKernelSettings OfProcess { get; } = new(FortranArithmetic.IsFused, FortranArithmetic.Accuracy, MaxVectorBitWidth);

    /// <summary>Gives what a context's kernel works by: what its options say, and the process's for what they leave unsaid.</summary>
    /// <param name="options">The context's options for the kernel.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The level is none there is, or the most bits a vector may have is fewer than none.</exception>
    internal static FortranKernelSettings ToKernelSettings(this FortranContextOptions.KernelOptions options)
    {
        if (options.FusedArithmeticAccuracy is { } accuracy && !Enum.IsDefined(accuracy))
        {
            throw new ArgumentOutOfRangeException(nameof(options), accuracy, "The level of accuracy is none there is.");
        }

        if (options.MaxVectorBitWidth is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.MaxVectorBitWidth, "The most bits a vector may have is no fewer than none.");
        }

        return OfProcess with
        {
            Accuracy = options.FusedArithmeticAccuracy ?? OfProcess.Accuracy,
            MaxVectorBitWidth = options.MaxVectorBitWidth ?? OfProcess.MaxVectorBitWidth,
        };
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
