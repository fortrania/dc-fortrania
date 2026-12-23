using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The levels of fused arithmetic against the exact result, by the orders
/// built for them: every level at least as near as strict arithmetic over
/// the tests, and each level's floor against the one below it on sums of
/// a thousand products, where the orders differ most.
/// </summary>
public unsafe class FusedAccuracyLevelTests
{
    // The shared dimensions: within a part, a group and a block, at their
    // edges, and over several blocks.
    private static readonly int[] Lengths = [3, 10, 64, 65, 200, 1000];

    public static TheoryData<string, string> LevelsAndKinds
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var level in new[] { nameof(FusedArithmeticAccuracy.Normal), nameof(FusedArithmeticAccuracy.High), nameof(FusedArithmeticAccuracy.Higher), nameof(FusedArithmeticAccuracy.Highest) })
            {
                foreach (var kind in new[] { "uniform", "signed", "wide" })
                {
                    data.Add(level, kind);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(LevelsAndKinds))]
    public void MultiplyMatrices_AtEachLevel_ShouldComeNoFurtherFromTheExactProductThanStrictOverTheTests(string level, string kind)
    {
        // Arrange
        var strict = new List<double>();
        var fused = new List<double>();

        // Act
        foreach (var shared in Lengths)
        {
            strict.AddRange(GetErrors(kind, shared, null));
            fused.AddRange(GetErrors(kind, shared, level));
        }

        // Assert
        fused.Average().ShouldBeLessThanOrEqualTo(strict.Average());
        fused.Max().ShouldBeLessThanOrEqualTo(strict.Max());
    }

    [Theory]
    [InlineData("uniform")]
    [InlineData("signed")]
    public void MultiplyMatrices_WhenTheLevelIsHigh_ShouldComeNearerThanNormalOverLongSums(string kind)
    {
        // Arrange & Act: a thousand products, four blocks; parts of 16 in
        // groups of 64 against parts of 128.
        var normal = GetErrors(kind, 1000, nameof(FusedArithmeticAccuracy.Normal));
        var high = GetErrors(kind, 1000, nameof(FusedArithmeticAccuracy.High));

        // Assert: measured at about two thirds; held to four fifths.
        high.Average().ShouldBeLessThanOrEqualTo(normal.Average() * 0.8);
    }

    [Theory]
    [InlineData("uniform", 1000)]
    [InlineData("signed", 1000)]
    [InlineData("uniform", 40)]
    [InlineData("signed", 40)]
    public void MultiplyMatrices_WhenTheLevelIsHigher_ShouldComeAsNearAsHigh(string kind, int shared)
    {
        // Arrange & Act
        var high = GetErrors(kind, shared, nameof(FusedArithmeticAccuracy.High));
        var higher = GetErrors(kind, shared, nameof(FusedArithmeticAccuracy.Higher));

        // Assert: the cascade's floor is the level's below. At forty
        // products the two orders are five parts of eight folded two ways,
        // and came within three parts in a hundred of each other over nine
        // hundred elements; two hundred here tell no nearer than a tenth.
        higher.Average().ShouldBeLessThanOrEqualTo(high.Average() * 1.1);
    }

    [Theory]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal))]
    [InlineData(nameof(FusedArithmeticAccuracy.High))]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher))]
    public void MultiplyMatrices_WhenASumIsOfManyBlocks_ShouldComeNearerForKeepingTheBlocksErrors(string level)
    {
        // Arrange & Act: sixteen blocks, where the blocks added one after
        // another are most of what is left of the error.
        var plain = GetErrors("uniform", 4096, level, isCompensated: false);
        var compensated = GetErrors("uniform", 4096, level);

        // Assert: measured at about a half to six tenths; held to three quarters.
        compensated.Average().ShouldBeLessThanOrEqualTo(plain.Average() * 0.75);
    }

    [Theory]
    [InlineData("uniform", 1000, 0.8)]
    [InlineData("signed", 1000, 0.5)]
    [InlineData("signed", 40, 0.5)]
    [InlineData("wide", 1000, 0.5)]
    public void MultiplyMatrices_WhenTheLevelIsHighest_ShouldComeNearerThanHigher(string kind, int shared, double within)
    {
        // Arrange & Act
        var higher = GetErrors(kind, shared, nameof(FusedArithmeticAccuracy.Higher));
        var highest = GetErrors(kind, shared, nameof(FusedArithmeticAccuracy.Highest));

        // Assert: with every error kept what is left is the last rounding,
        // two thirds of the cascade's error on values of one sign and a
        // quarter and less where they cancel.
        highest.Average().ShouldBeLessThanOrEqualTo(higher.Average() * within);
        highest.Max().ShouldBeLessThanOrEqualTo(higher.Max());
    }

    // The error of each element of a product of twenty rows and ten
    // columns against the sum of its products' sizes: by strict arithmetic
    // where no level is named, and otherwise by the order the level takes
    // a sum of this length in, with its compensation or without,
    // worked out by the scalar backend, whose bytes the SIMD backend gives.
    private static List<double> GetErrors(string kind, int shared, string? level, bool isCompensated = true)
    {
        const int Rows = 20;
        const int Columns = 10;
        var random = new Random(shared);
        var left = new double[Rows * shared];
        var right = new double[shared * Columns];
        for (var index = 0; index < left.Length; index++)
        {
            left[index] = Next(random, kind);
        }

        for (var index = 0; index < right.Length; index++)
        {
            right[index] = Next(random, kind);
        }

        var product = new double[Rows * Columns];
        fixed (double* l = left, r = right, p = product)
        {
            if (level is null)
            {
                MatrixProductKernel.Scalar.MultiplyMatrices<double, StrictArithmetic<double>>(l, Rows, r, shared, p, Rows, Columns, shared);
            }
            else
            {
                var order = SummationOrder.Choose(Enum.Parse<FusedArithmeticAccuracy>(level), shared);
                if (!isCompensated)
                {
                    order = order with { CompensationBlockCount = 0 };
                }

                MatrixProductKernel.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(l, Rows, r, shared, p, Rows, Columns, shared, order);
            }
        }

        var errors = new List<double>();
        var row = new double[shared];
        for (var column = 0; column < Columns; column++)
        {
            for (var at = 0; at < Rows; at++)
            {
                for (var step = 0; step < shared; step++)
                {
                    row[step] = left[at + (step * Rows)];
                }

                errors.Add(ExactReferee.GetRelativeError(row, right.AsSpan(column * shared, shared), product[at + (column * Rows)]));
            }
        }

        return errors;
    }

    // Values all of one sign, of both signs, and over sixty powers of two.
    private static double Next(Random random, string kind) => kind switch
    {
        "uniform" => random.NextDouble(),
        "signed" => random.NextDouble() - 0.5,
        _ => (random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-30, 31)),
    };
}
