using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Fused arithmetic against strict, both measured against the exact result:
/// over the tests, fused arithmetic's mean error is no larger and its
/// largest no larger, as <c>docs/planned/optimization.md</c> asks before
/// fused arithmetic may stand in for strict; and over long sums, which it
/// takes in parts, it comes clearly nearer.
/// </summary>
public unsafe class FusedArithmeticPrecisionTests
{
    // The shared dimensions: within one part of a sum, at its edge, and
    // over several.
    private static readonly int[] Lengths = [3, 10, 64, 65, 200, 1000];

    public static TheoryData<string> Kinds => new() { "uniform", "signed", "wide" };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void MultiplyMatrices_WhenFused_ShouldComeNoFurtherFromTheExactProductOverTheTests(string kind)
    {
        // Arrange
        var strict = new List<double>();
        var fused = new List<double>();

        // Act
        foreach (var shared in Lengths)
        {
            strict.AddRange(GetErrors<StrictArithmetic<double>>(kind, shared));
            fused.AddRange(GetErrors<FusedArithmetic<double>>(kind, shared));
        }

        // Assert
        fused.Average().ShouldBeLessThanOrEqualTo(strict.Average());
        fused.Max().ShouldBeLessThanOrEqualTo(strict.Max());
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void MultiplyMatrices_WhenFusedOverLongSums_ShouldComeAtLeastTwiceAsNear(string kind)
    {
        // Arrange & Act: a thousand products, sixteen parts.
        var strict = GetErrors<StrictArithmetic<double>>(kind, 1000);
        var fused = GetErrors<FusedArithmetic<double>>(kind, 1000);

        // Assert
        fused.Average().ShouldBeLessThanOrEqualTo(strict.Average() / 2);
        fused.Max().ShouldBeLessThanOrEqualTo(strict.Max() / 2);
    }

    // The error of each element of a product of twenty rows and ten
    // columns, worked out by the scalar backend, which the SIMD backend
    // gives the bytes of, against the sum of its products' sizes.
    private static List<double> GetErrors<TArithmetic>(string kind, int shared)
        where TArithmetic : struct, IFortranArithmetic<double>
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
            FortranKernel.Scalar.MultiplyMatrices<double, TArithmetic>(l, Rows, r, shared, p, Rows, Columns, shared);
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
