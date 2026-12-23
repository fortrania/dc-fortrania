using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The longest chain of a sum in an order: that it is what the order's
/// definition gives, counted step by step; what it is for each level; and
/// that no sum the kernel takes lies farther from the exact one than its
/// chain allows.
/// </summary>
public unsafe class SummationOrderChainTests
{
    // Half a unit in the last place of a double, over one.
    private const double HalfUnit = 1.0 / (1L << 53);

    private static readonly string[] Orders =
    [
        "P128.k256.c8", "P8.k256.c8", "T16-64.k256.c8", "C8.k256.c8", "S8",
        "P128.k256", "P256.k256", "P8", "P16.k64.c4", "T8-32.k128.c2", "T16-64", "C8", "C4.k64", "C8.k256.c3", "C16.k100.c8", "S16", "S2",
    ];

    public static TheoryData<string> OrderCodes => [.. Orders];

    [Theory]
    [MemberData(nameof(OrderCodes))]
    public void GetLongestChain_ShouldBeWhatTheOrdersDefinitionCountsToStepByStep(string code)
    {
        // Arrange
        var order = SummationOrder.Parse(code);

        // Act and assert: every length to past the blocks that are compensated, and some far past.
        for (long length = 0; length <= 2600; length++)
        {
            order.GetLongestChain(length).ShouldBe(CountLongestChain(order, length), $"{code} over {length}");
        }

        foreach (var length in (long[])[4096, 10_000, 65_536, 100_003])
        {
            order.GetLongestChain(length).ShouldBe(CountLongestChain(order, length), $"{code} over {length}");
        }
    }

    [Theory]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 16, 16)]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 64, 64)]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 128, 128)]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 256, 129)]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 1024, 132)]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 1792, 135)]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 1793, 130)]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 1_000_000, 130)]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 16, 9)]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 64, 15)]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 256, 22)]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 1024, 25)]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 1792, 28)]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 1_000_000, 23)]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 16, 9)]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 64, 11)]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 248, 16)]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 256, 13)]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 1024, 16)]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 1792, 19)]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 1_000_000, 14)]
    [InlineData(nameof(FusedArithmeticAccuracy.Highest), 16, 1)]
    [InlineData(nameof(FusedArithmeticAccuracy.Highest), 1_000_000, 1)]
    public void GetLongestChain_OfALevelsOrder_ShouldBeTheLevelsCeilingAtThatLength(string level, int length, long expected)
    {
        // Arrange
        var order = SummationOrder.Choose(Enum.Parse<FusedArithmeticAccuracy>(level), length);

        // Act and assert
        order.GetLongestChain(length).ShouldBe(expected);
    }

    [Theory]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), 135)]
    [InlineData(nameof(FusedArithmeticAccuracy.High), 28)]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), 19)]
    [InlineData(nameof(FusedArithmeticAccuracy.Highest), 1)]
    public void GetLongestChain_OfALevelsOrder_ShouldNeverPassTheLevelsCeilingWhateverTheShape(string level, long ceiling)
    {
        // Arrange: whole arrays, a matrix by a vector and a vector by a matrix, which take lanes.
        var accuracy = Enum.Parse<FusedArithmeticAccuracy>(level);
        long longest = 0;

        // Act
        for (var length = 1; length <= 5000; length++)
        {
            foreach (var (rows, columns) in ((long, long)[])[(7, 5), (1, 1), (3, 1), (64, 1), (1, 9)])
            {
                longest = Math.Max(longest, SummationOrder.Choose(accuracy, rows, columns, length).GetLongestChain(length));
            }
        }

        // Assert: reached, and not passed.
        longest.ShouldBe(ceiling);
    }

    [Theory]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal))]
    [InlineData(nameof(FusedArithmeticAccuracy.High))]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher))]
    [InlineData(nameof(FusedArithmeticAccuracy.Highest))]
    public void MultiplyMatrices_ShouldLieNoFartherFromTheExactSumsThanTheChainAllows(string level)
    {
        // Arrange: sums that cancel, sums of one sign, and factors of many sizes.
        var accuracy = Enum.Parse<FusedArithmeticAccuracy>(level);
        var random = new Random(20261223);
        foreach (var length in (int[])[1, 2, 7, 8, 9, 16, 31, 64, 65, 127, 128, 129, 248, 256, 257, 504, 1000, 1792, 1793, 2600])
        {
            foreach (var (rows, columns) in ((int, int)[])[(1, 1), (5, 1), (1, 3), (3, 2)])
            {
                for (var kind = 0; kind < 3; kind++)
                {
                    var left = MakeValues(random, rows * length, kind);
                    var right = MakeValues(random, length * columns, kind);
                    var product = new double[rows * columns];
                    var order = SummationOrder.Choose(accuracy, rows, columns, length);

                    // Act: the definition of the order, which every routine of the kernel gives the bits of.
                    fixed (double* l = left, r = right, p = product)
                    {
                        MatrixProductKernel.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(l, rows, r, length, p, rows, columns, length, order);
                    }

                    // Assert: the chain's rounding errors, each of half a unit of a
                    // sum no larger than the sizes' with the errors before it.
                    var chain = order.GetLongestChain(length);
                    var allowed = chain * HalfUnit * (1 + (2 * chain * HalfUnit));
                    for (var column = 0; column < columns; column++)
                    {
                        for (var row = 0; row < rows; row++)
                        {
                            var ofLeft = new double[length];
                            for (var step = 0; step < length; step++)
                            {
                                ofLeft[step] = left[row + (step * rows)];
                            }

                            var error = ExactReferee.GetRelativeError(ofLeft, right.AsSpan(column * length, length), product[row + (column * rows)]);
                            error.ShouldBeLessThanOrEqualTo(allowed, $"{level}, {order} over {length}, {rows} by {columns}, kind {kind}");
                        }
                    }
                }
            }
        }
    }

    private static double[] MakeValues(Random random, int count, int kind)
    {
        var values = new double[count];
        for (var index = 0; index < count; index++)
        {
            values[index] = kind switch
            {
                // Of both signs: sums that cancel.
                0 => random.NextDouble() - 0.5,

                // Of one sign and near one another: every rounding the same way as often as chance has it.
                1 => 1 + (random.NextDouble() / 3),

                // Of many sizes.
                _ => (random.NextDouble() - 0.5) * Math.ScaleB(1, random.Next(-20, 21)),
            };
        }

        return values;
    }

    // The longest chain counted as the definition goes: a product added
    // to a sum makes the sum's chain one longer, and an addition of two
    // sums makes one of the longer of theirs and one more.
    private static long CountLongestChain(SummationOrder order, long length)
    {
        if (length <= 0)
        {
            return 0;
        }

        if (order.Kind == SummationKind.Compensated)
        {
            return 1;
        }

        var deepest = order.BlockDepth > 0 ? order.BlockDepth : length;
        var isCompensated = order.IsCompensatedOver(length);
        long total = 0;
        long longestOfBlocks = 0;
        for (long first = 0; first < length; first += deepest)
        {
            var ofBlock = CountBlock(order, Math.Min(deepest, length - first));
            longestOfBlocks = Math.Max(longestOfBlocks, ofBlock);
            total = first == 0 ? ofBlock : Math.Max(total, ofBlock) + 1;
        }

        // Compensated, the additions of blocks round nothing that is not
        // added back, but for the adding back.
        return isCompensated ? longestOfBlocks + 1 : total;
    }

    private static long CountBlock(SummationOrder order, long depth)
    {
        if (order.Kind == SummationKind.Stripes)
        {
            var lanes = new long[order.PartLength];
            for (long step = 0; step < depth; step++)
            {
                lanes[step & (order.PartLength - 1)]++;
            }

            for (var width = order.PartLength; width > 1; width /= 2)
            {
                for (var index = 0; index < width / 2; index++)
                {
                    lanes[index] = Math.Max(lanes[index], lanes[index + (width / 2)]) + 1;
                }
            }

            return lanes[0];
        }

        var part = order.PartLength > 0 ? order.PartLength : depth;
        if (order.Kind == SummationKind.Cascade)
        {
            var held = new long[64];
            long count = 0;
            for (long first = 0; first < depth; first += part)
            {
                var ofPart = Math.Min(depth, first + part) - first;
                var level = 0;
                for (var bits = count; (bits & 1) == 1; bits >>= 1, level++)
                {
                    ofPart = Math.Max(held[level], ofPart) + 1;
                }

                held[level] = ofPart;
                count++;
            }

            var top = System.Numerics.BitOperations.Log2((ulong)count);
            var ofCascade = held[top];
            for (var below = top - 1; below >= 0; below--)
            {
                if (((count >> below) & 1) == 1)
                {
                    ofCascade = Math.Max(ofCascade, held[below]) + 1;
                }
            }

            return ofCascade;
        }

        var group = order.Kind == SummationKind.Tiers ? order.GroupLength : depth;
        long ofBlock = 0;
        for (long outer = 0; outer < depth; outer += group)
        {
            var end = Math.Min(depth, outer + group);
            long ofGroup = 0;
            for (var first = outer; first < end; first += part)
            {
                var ofPart = Math.Min(end, first + part) - first;
                ofGroup = first == outer ? ofPart : Math.Max(ofGroup, ofPart) + 1;
            }

            ofBlock = outer == 0 ? ofGroup : Math.Max(ofBlock, ofGroup) + 1;
        }

        return ofBlock;
    }
}
