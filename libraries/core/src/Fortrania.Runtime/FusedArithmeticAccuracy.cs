// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Fortrania.Runtime;

/// <summary>
/// How near the exact result fused arithmetic is asked to come: a floor,
/// which the kernel may do better than where that costs nothing.
/// </summary>
/// <remarks>
/// The numbers keep the order, so that one level can be compared with
/// another, and put the default at zero, which is what a value nobody set
/// holds. A setting names a level and never gives its number.
/// <c>docs/planned/optimization.md</c> has what each level is to run.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
enum FusedArithmeticAccuracy
{
    /// <summary>The fastest: nearer than a sum taken a block at a time, at the same cost.</summary>
    Normal = -2,

    /// <summary>About as near as the reference compiler's library, for a little more time.</summary>
    High = -1,

    /// <summary>Nearer than that at nearly every length; the default.</summary>
    Higher = 0,

    /// <summary>Every digit the type holds, on sums that cancel too, at several times the cost.</summary>
    Highest = 1,
}
