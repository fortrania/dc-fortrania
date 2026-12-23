// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

namespace Fortrania.Runtime;

/// <summary>
/// How carefully the kernel takes its arithmetic: what it promises of how
/// near a result comes to the exact one, a floor, which the kernel may do
/// better than where that costs nothing.
/// </summary>
/// <remarks>
/// The numbers keep the order, so that one level can be compared with
/// another, and are never changed once given: a program compiled against
/// a level holds its number. One is kept free between the first two. A
/// setting names a level and never gives its number.
/// <c>docs/design/fused-arithmetic.md</c> has what each level runs, and
/// the ceiling each puts on a sum's error.
/// </remarks>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
enum ArithmeticAccuracy
{
    /// <summary>
    /// The plain loop's result, to the bit: every product and every sum
    /// rounded where it is written, each sum in order from end to end.
    /// What a reference is matched by; its error grows with a sum's length.
    /// </summary>
    Basic = 0,

    /// <summary>The fastest of those that take a sum in an order of their own, a product and its sum rounded once: nearer than a sum taken a block at a time, at the same cost.</summary>
    Medium = 2,

    /// <summary>About as near as the reference compiler's library, for a little more time.</summary>
    High = 3,

    /// <summary>Nearer than that at nearly every length; what a kernel takes where nobody says.</summary>
    Higher = 4,

    /// <summary>Every digit the type holds, on sums that cancel too, at several times the cost.</summary>
    Highest = 5,
}
