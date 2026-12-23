// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Fortrania.Runtime;

/// <summary>
/// What a kernel works by, settled once as the kernel is made and the same
/// for its life: whoever wants another makes another kernel. The planner
/// takes it with a routine's sizes, so that no routine of the kernel asks
/// the process anything.
/// </summary>
/// <param name="IsFused">Whether the kernel's routines take fused arithmetic, a product and its sum rounded once.</param>
/// <param name="Accuracy">The level fused arithmetic is held to.</param>
/// <param name="MaxVectorBitWidth">The most bits a vector may have; the largest number there is, for every width the processor has.</param>
/// <remarks>
/// Where its parts come from is not the kernel's to know: whoever makes
/// a kernel says them, and the kernel reads no setting and no environment
/// variable. <c>docs/design/optimization.md</c> has what each does.
/// </remarks>
internal readonly record struct KernelOptions(bool IsFused, FusedArithmeticAccuracy Accuracy, int MaxVectorBitWidth);
