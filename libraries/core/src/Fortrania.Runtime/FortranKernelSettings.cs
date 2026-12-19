// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <summary>
/// What a context's kernel works by, settled once as the context is made
/// and the same for its life: whoever wants another makes another context.
/// The planner takes it with a routine's sizes, so that no routine of the
/// kernel asks the process anything.
/// </summary>
/// <param name="IsFused">Whether the kernel's routines take fused arithmetic, which is the process's to say and no context's.</param>
/// <param name="Accuracy">The level fused arithmetic is held to.</param>
/// <param name="MaxVectorBitWidth">The most bits a vector may have; the largest number there is, for every width the processor has.</param>
/// <remarks>
/// A value the context's options leave unset is the process's: its
/// application's settings and its environment variables, read once.
/// <c>docs/design/optimization.md</c> has the settings.
/// </remarks>
internal readonly record struct FortranKernelSettings(bool IsFused, FusedArithmeticAccuracy Accuracy, int MaxVectorBitWidth)
{
    /// <summary>Gets what the process says, which a context that says nothing works by.</summary>
    internal static FortranKernelSettings OfProcess { get; } = new(FortranArithmetic.IsFused, FortranArithmetic.Accuracy, FortranKernelVectors.MaxBitWidth);

    /// <summary>Settles what a context's kernel works by from the context's options.</summary>
    /// <param name="options">What the host said of the kernel.</param>
    /// <returns>The settings: each the host's where it gave one, and the process's otherwise.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The level is none there is, or the bits are fewer than none.</exception>
    internal static FortranKernelSettings From(FortranContextOptions.KernelOptions options)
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
}
