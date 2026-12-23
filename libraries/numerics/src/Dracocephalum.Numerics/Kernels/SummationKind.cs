// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

namespace Dracocephalum.Numerics.Kernels;

/// <summary>
/// The kinds of order fused arithmetic takes a sum of products in, each
/// with the letter that opens its code in <see cref="SummationOrder"/>.
/// </summary>
internal enum SummationKind
{
    /// <summary><c>P</c>: parts, each one sum, added one after another.</summary>
    Parts,

    /// <summary><c>T</c>: tiers, parts added one after another into groups, and the groups likewise.</summary>
    Tiers,

    /// <summary><c>C</c>: a cascade, parts folded in pairs as a counter in binary carries, so that they make a tree.</summary>
    Cascade,

    /// <summary><c>S</c>: stripes, so many lanes along the sum, each the products that many apart added one after another, and the lanes added the halves together until one is left.</summary>
    Stripes,

    /// <summary><c>D</c>: every product and every addition with its error kept and added at the end.</summary>
    Compensated,
}
