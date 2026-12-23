// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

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
/// Where its parts come from is not the kernel's to know: the runtime
/// fills it from a context's options and the process's settings,
/// <see cref="FortranContextOptionsExtensions"/>.
/// <c>docs/design/optimization.md</c> has the settings.
/// </remarks>
internal readonly record struct FortranKernelSettings(bool IsFused, FusedArithmeticAccuracy Accuracy, int MaxVectorBitWidth);
