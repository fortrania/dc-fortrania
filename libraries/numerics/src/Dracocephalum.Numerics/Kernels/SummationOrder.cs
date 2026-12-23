// SPDX-License-Identifier: Apache-2.0
// Part of Dracocephalum.Numerics: kernels of numerical work over many elements at once.

#nullable enable

using System;
using System.Globalization;
using System.Numerics;

namespace Dracocephalum.Numerics.Kernels;

/// <summary>
/// The order fused arithmetic takes one sum of products in: the one part
/// of a plan that changes a result's bits, and the only one. It follows
/// the level asked for and the length of the sum, and nothing of the
/// machine.
/// </summary>
/// <param name="Kind">How the parts of a block are gathered.</param>
/// <param name="PartLength">How many products one part sums, or 0 for a block in one part; for stripes, how many lanes a block is taken in.</param>
/// <param name="GroupLength">For tiers, how many products a group of parts holds; 0 otherwise.</param>
/// <param name="BlockDepth">How many products a block holds, each block's sum being added to the product, or 0 for the whole sum in one block.</param>
/// <param name="CompensationBlockCount">From how many blocks the adding of blocks keeps its rounding errors, or 0 for never.</param>
/// <remarks>
/// Written as a short code, which <see cref="ToString"/> gives and
/// <see cref="Parse"/> reads: the kind's letter and its lengths, then the
/// block's depth after <c>.k</c> and the compensation after <c>.c</c>, as
/// <c>T16-64.k256.c8</c>. The depth is what libraries of linear algebra
/// call KC. A value nobody set is one sum from end to end, <c>P0</c>.
/// <c>docs/planned/optimization.md</c> has the orders, what each costs and
/// how near it comes.
/// </remarks>
internal readonly record struct SummationOrder(
    SummationKind Kind,
    int PartLength,
    int GroupLength,
    int BlockDepth,
    int CompensationBlockCount)
{
    // A block of the second matrix this deep, a tile of fourteen columns
    // wide, fills most of a first cache of 32 kilobytes, and compensating
    // per block of this depth cost a tenth where blocks of 128 cost four.
    private const int Depth = 256;

    // Below this many blocks their additions are too few to matter.
    private const int CompensatedFrom = 8;

    // The lanes of a sum taken in stripes, and what it is taken so for.
    // The lengths: against the other orders it is as near as the default
    // level from 8 products to 128, and less near past that. The rows: in
    // a product of one column it took half the time of parts, which have
    // one sum under way there where this has eight, up to 128 rows; about
    // their time at 200 to 300; and a fifth more on taller ones, which
    // wait on memory and not on the arithmetic. A product of one row has
    // no such limit on its columns: each is a sum of its own, of two runs
    // of elements that lie one after another.
    private const int Lanes = 8;
    private const int LongestInLanes = 128;
    private const int TallestInLanes = 128;

    // The shortest sums taken in lanes. Lanes are set up and added
    // together for every sum, which a short one does not earn back:
    // against each level's own order, one element of 8 products took
    // twice the time in lanes and one of 16 a third more, level at 24;
    // one row by 3 and by 8 columns of 8 products a quarter and a sixth
    // more, and three fifths to four fifths of it from 16; 3 rows by one
    // column of 8 products two fifths more, where 4 rows and more were
    // level or ahead from 8.
    private const int ShortestInLanes = 8;
    private const int ShortestInLanesOfFewRows = 16;
    private const int ShortestInLanesOfOneElement = 24;
    private const int FewestRowsOfShortLanes = 4;

    /// <summary>Chooses the order a level takes the sums of a product in, by the product's shape.</summary>
    /// <param name="accuracy">The level asked for.</param>
    /// <param name="rows">How many rows the product has.</param>
    /// <param name="columns">How many columns the product has.</param>
    /// <param name="length">How many products each sum has.</param>
    /// <returns>The order: the same for the same level and shape on every machine.</returns>
    /// <remarks>
    /// A product of one column and no more than 128 rows, a matrix by a
    /// vector, and a product of one row, a vector by a matrix, take their
    /// sums in lanes where they are of 8 to 128 products, of 16 at least
    /// with fewer than 4 rows and of 24 on one element, at every level
    /// but the last: the order is nearer than each of them asks and
    /// faster than any other there. Every other product takes what its
    /// length alone asks.
    /// </remarks>
    internal static SummationOrder Choose(ArithmeticAccuracy accuracy, long rows, long columns, int length) =>
        ((columns == 1 && rows is >= 1 and <= TallestInLanes) || (rows == 1 && columns >= 1))
        && length >= GetShortestInLanes(rows, columns) && length <= LongestInLanes
        && accuracy is ArithmeticAccuracy.Medium or ArithmeticAccuracy.High or ArithmeticAccuracy.Higher
            ? new(SummationKind.Stripes, Lanes, 0, 0, 0)
            : Choose(accuracy, length);

    // The fewest products a sum of a product of one column or one row has
    // to be taken in lanes, by the product's shape.
    private static int GetShortestInLanes(long rows, long columns)
    {
        if (columns == 1 && rows >= FewestRowsOfShortLanes)
        {
            return ShortestInLanes;
        }

        return rows == 1 && columns == 1 ? ShortestInLanesOfOneElement : ShortestInLanesOfFewRows;
    }

    /// <summary>Chooses the order a level takes a sum of a given length in, whatever the product's shape.</summary>
    /// <param name="accuracy">The level asked for.</param>
    /// <param name="length">How many products the sum has.</param>
    /// <returns>The order: the same for the same level and length on every machine.</returns>
    internal static SummationOrder Choose(ArithmeticAccuracy accuracy, int length) => accuracy switch
    {
        ArithmeticAccuracy.Medium => new(SummationKind.Parts, 128, 0, Depth, CompensatedFrom),

        // The best part is as long as the square root of what it divides:
        // 16 in groups of 64, and 8 where the sum is shorter than a group.
        ArithmeticAccuracy.High => length <= 64
            ? new(SummationKind.Parts, 8, 0, Depth, CompensatedFrom)
            : new(SummationKind.Tiers, 16, 64, Depth, CompensatedFrom),
        ArithmeticAccuracy.Higher => new(SummationKind.Cascade, 8, 0, Depth, CompensatedFrom),
        ArithmeticAccuracy.Highest => new(SummationKind.Compensated, 0, 0, 0, 0),

        // The first level has no order of its own: its sum is the plain
        // loop's, in strict arithmetic, which is planned apart.
        _ => throw new ArgumentOutOfRangeException(nameof(accuracy), accuracy, "The level names no order of a sum: the first is the plain loop's, and any other is none there is."),
    };

    /// <summary>
    /// Gives the longest chain of a sum of a given length in this order:
    /// the most operations that round which any one product's share of
    /// the sum passes through, from the product to the result. It is
    /// what the order promises of a sum's error, whatever the values:
    /// no more than the chain times half a unit in the last place of the
    /// type, of the sum of the products' sizes, to the first order.
    /// </summary>
    /// <param name="length">How many products the sum has.</param>
    /// <returns>
    /// The chain. For the order that keeps every rounding error it is
    /// one, the rounding of the result: what that order adds beside is
    /// of the square of the type's unit, and not of a chain.
    /// </returns>
    /// <remarks>
    /// A product and its addition round once in fused arithmetic, so a
    /// part of so many products is a chain of as many. Parts, groups and
    /// blocks added one after another each put an addition on the path
    /// of the first of them; a cascade puts one for each level a part is
    /// carried through and one for each sum held beside it at the end;
    /// lanes put three, for eight of them. Blocks whose additions keep
    /// their rounding errors put one, the adding of the errors at the
    /// end, however many they are: which is why a level's chain does not
    /// go on growing with the sum.
    /// </remarks>
    internal long GetLongestChain(long length)
    {
        if (length <= 0)
        {
            return 0;
        }

        if (Kind == SummationKind.Compensated)
        {
            return 1;
        }

        if (BlockDepth <= 0 || length <= BlockDepth)
        {
            return GetLongestChainOfBlock(length);
        }

        // The first block's sum is in every addition of a block after it,
        // and the last block's in one. The last is looked at for itself:
        // not full, a cascade may hold more sums of it at its end than of
        // a full block, and so have the longer chain within.
        var blocks = (length + BlockDepth - 1) / BlockDepth;
        var ofFirst = GetLongestChainOfBlock(BlockDepth);
        var ofLast = GetLongestChainOfBlock(length - ((blocks - 1) * BlockDepth));

        // Where the additions keep their errors, each sum is in the one
        // addition that rounds: that of the errors, at the end.
        return IsCompensatedOver(length)
            ? Math.Max(ofFirst, ofLast) + 1
            : Math.Max(ofFirst + blocks - 1, ofLast + 1);
    }

    // The longest chain within one block of so many products.
    private long GetLongestChainOfBlock(long depth)
    {
        if (Kind == SummationKind.Stripes)
        {
            // The first lane has the most products, and each halving of
            // the lanes adds once.
            return ((depth + PartLength - 1) / PartLength) + BitOperations.Log2((uint)PartLength);
        }

        var part = PartLength > 0 ? Math.Min(PartLength, depth) : depth;
        var parts = (depth + part - 1) / part;
        if (Kind == SummationKind.Cascade)
        {
            // The first part is carried to the highest level held, and
            // then added to with each sum held below it.
            return part + BitOperations.Log2((ulong)parts) + BitOperations.PopCount((ulong)parts) - 1;
        }

        // Parts added one after another within a group, and groups within
        // the block: the first part of the first group is in every one.
        var group = Kind == SummationKind.Tiers && GroupLength > 0 ? Math.Min(GroupLength, depth) : depth;
        var partsOfGroup = (group + part - 1) / part;
        var groups = (depth + group - 1) / group;
        return part + partsOfGroup - 1 + groups - 1;
    }

    /// <summary>Says whether a sum of a given length has its blocks' additions compensated in this order: where it has blocks, and as many as the order compensates from.</summary>
    /// <param name="length">How many products the sum has.</param>
    /// <returns>Whether each addition of a block keeps its rounding error.</returns>
    internal bool IsCompensatedOver(long length) =>

        // As many blocks as it compensates from, a last one not full among
        // them, is more products than one block fewer holds: asked so, and
        // not by dividing, since every product of matrices asks it.
        CompensationBlockCount > 0 && BlockDepth > 0 && length > (CompensationBlockCount - 1L) * BlockDepth;

    /// <summary>Reads an order from its code.</summary>
    /// <param name="code">The code, as <see cref="ToString"/> writes it.</param>
    /// <returns>The order.</returns>
    /// <exception cref="FormatException">The text is not the code of an order.</exception>
    internal static SummationOrder Parse(string code) =>
        TryParse(code, out var order) ? order : throw new FormatException($"'{code}' is not the code of a summation order, such as T16-64.k256.c8.");

    /// <summary>Reads an order from its code, where the text is one.</summary>
    /// <param name="code">The text.</param>
    /// <param name="order">The order, where the text is the code of one.</param>
    /// <returns>Whether the text is the code of an order.</returns>
    internal static bool TryParse(string? code, out SummationOrder order)
    {
        order = default;
        if (string.IsNullOrEmpty(code))
        {
            return false;
        }

        var pieces = code.Split('.');
        if (pieces[0].Length == 0)
        {
            return false;
        }

        var lengths = pieces[0].AsSpan(1);
        int part = 0, group = 0, depth = 0, compensated = 0;
        SummationKind kind;
        switch (pieces[0][0])
        {
            case 'P' when TryParseLength(lengths, out part):
                kind = SummationKind.Parts;
                break;
            case 'S' when TryParseLength(lengths, out part) && part >= 2 && int.IsPow2(part):
                kind = SummationKind.Stripes;
                break;
            case 'C' when TryParseLength(lengths, out part) && part > 0:
                kind = SummationKind.Cascade;
                break;
            case 'T' when lengths.IndexOf('-') is var dash and > 0
                && TryParseLength(lengths[..dash], out part) && TryParseLength(lengths[(dash + 1)..], out group)
                && part > 0 && group > part && group % part == 0:
                kind = SummationKind.Tiers;
                break;

            // The 2 is the method's own: Dot2, twice the working precision.
            case 'D' when lengths is "2" && pieces.Length == 1:
                kind = SummationKind.Compensated;
                break;
            default:
                return false;
        }

        foreach (var piece in pieces.AsSpan(1))
        {
            // Each suffix once, the depth before the compensation, as written.
            if (piece.StartsWith('k') && depth == 0 && compensated == 0 && TryParseLength(piece.AsSpan(1), out depth) && depth > 0)
            {
                continue;
            }

            if (piece.StartsWith('c') && compensated == 0 && TryParseLength(piece.AsSpan(1), out compensated) && compensated > 0)
            {
                continue;
            }

            return false;
        }

        order = new(kind, part, group, depth, compensated);
        return true;
    }

    /// <summary>Writes the order as its code.</summary>
    /// <returns>The code, which <see cref="Parse"/> reads back to the same order.</returns>
    public override string ToString()
    {
        var code = Kind switch
        {
            SummationKind.Parts => string.Create(CultureInfo.InvariantCulture, $"P{PartLength}"),
            SummationKind.Tiers => string.Create(CultureInfo.InvariantCulture, $"T{PartLength}-{GroupLength}"),
            SummationKind.Cascade => string.Create(CultureInfo.InvariantCulture, $"C{PartLength}"),
            SummationKind.Stripes => string.Create(CultureInfo.InvariantCulture, $"S{PartLength}"),
            SummationKind.Compensated => "D2",
            _ => throw new InvalidOperationException($"No code is defined for the kind {Kind}."),
        };

        if (BlockDepth > 0)
        {
            code += string.Create(CultureInfo.InvariantCulture, $".k{BlockDepth}");
        }

        if (CompensationBlockCount > 0)
        {
            code += string.Create(CultureInfo.InvariantCulture, $".c{CompensationBlockCount}");
        }

        return code;
    }

    // A length is digits alone: no sign, no space, whatever the culture.
    private static bool TryParseLength(ReadOnlySpan<char> text, out int length) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out length);
}
