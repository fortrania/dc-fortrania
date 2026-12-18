using System.Numerics;
using System.Runtime.InteropServices;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The kernel's SIMD backend against its scalar backend, under each
/// arithmetic built, bit for bit: at every size around the width of the
/// processor's vectors and around the kernel's blocks, with columns further
/// apart than their rows need, and with values that are no number,
/// infinite, or zeros of either sign. And what a dispatch gives where there
/// is nothing to do.
/// </summary>
public unsafe class FortranKernelTests
{
    public static TheoryData<int, int, int, int, int> Shapes => new()
    {
        // Rows, columns, shared, and how much further apart than they need
        // the columns of the first matrix and of the second lie.
        { 0, 3, 4, 0, 0 },
        { 3, 0, 4, 0, 0 },
        { 3, 4, 0, 0, 0 },
        { 1, 1, 1, 0, 0 },
        { 7, 5, 3, 0, 0 },
        { 8, 4, 16, 0, 0 },
        { 9, 9, 9, 2, 1 },
        { 17, 6, 33, 0, 0 },
        { 31, 7, 130, 5, 3 },
        { 64, 4, 128, 0, 0 },
        { 65, 5, 129, 0, 0 },
        { 257, 9, 7, 1, 0 },
        { 300, 13, 260, 0, 4 },
        { 1, 40, 50, 6, 0 },
        { 40, 1, 50, 0, 0 },
        { 520, 3, 70, 1, 0 },
    };

    [Theory]
    [MemberData(nameof(Shapes))]
    public void MultiplyMatrices_WhenGivenRealsOfDoublePrecision_ShouldGiveTheScalarProductsBits(int rows, int columns, int shared, int leftGap, int rightGap)
    {
        // Arrange: values over thirty powers of two either way, so that a
        // sum taken in any other order comes to other bits.
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<double, StrictArithmetic<double>>(rows, columns, shared, leftGap, rightGap, () => (random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-30, 31)));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void MultiplyMatrices_WhenGivenRealsOfSinglePrecision_ShouldGiveTheScalarProductsBits(int rows, int columns, int shared, int leftGap, int rightGap)
    {
        // Arrange
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<float, StrictArithmetic<float>>(rows, columns, shared, leftGap, rightGap, () => (float)((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-20, 21))));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void MultiplyMatrices_WhenGivenIntegers_ShouldGiveTheScalarProduct(int rows, int columns, int shared, int leftGap, int rightGap)
    {
        // Arrange: large enough that sums wrap past the type's range.
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<int, StrictArithmetic<int>>(rows, columns, shared, leftGap, rightGap, () => random.Next(-100_000, 100_000));
    }

    [Fact]
    public void MultiplyMatrices_WhenGivenValuesThatAreNoNumberInfiniteOrZero_ShouldGiveTheScalarProductsBits()
    {
        // Arrange
        double[] special = [double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0.0, -0.0, double.Epsilon, -double.MaxValue, 1.0, -1.0];
        var random = new Random(7);

        // Act & Assert
        AssertSameAsScalar<double, StrictArithmetic<double>>(23, 6, 21, 1, 1, () => special[random.Next(special.Length)]);
    }

    [Fact]
    public void MultiplyMatrices_WhenNothingIsShared_ShouldGiveZeros()
    {
        // Arrange
        var product = new double[6];
        Array.Fill(product, 99.0);
        var left = new double[1];
        var right = new double[1];

        // Act
        fixed (double* l = left, r = right, p = product)
        {
            FortranKernel.MultiplyMatrices(l, 2, r, 0, p, 2, 3, 0);
        }

        // Assert
        product.ShouldAllBe(element => element == 0.0);
    }

    // The product of the SIMD backend and the scalar backend's, under one
    // arithmetic, of two matrices filled by what is given, the bytes of the
    // two compared. The SIMD backend is called whether or not the platform
    // has vectors, which then works them one element at a time.
    private static void AssertSameAsScalar<T, TArithmetic>(int rows, int columns, int shared, int leftGap, int rightGap, Func<T> next)
        where T : unmanaged, INumber<T>
        where TArithmetic : struct, IFortranArithmetic<T>
    {
        var leftColumnStride = rows + leftGap;
        var rightColumnStride = shared + rightGap;
        var left = new T[Math.Max(1, leftColumnStride * shared)];
        var right = new T[Math.Max(1, rightColumnStride * columns)];
        for (var index = 0; index < left.Length; index++)
        {
            left[index] = next();
        }

        for (var index = 0; index < right.Length; index++)
        {
            right[index] = next();
        }

        var product = new T[Math.Max(1, rows * columns)];
        var expected = new T[product.Length];
        fixed (T* l = left, r = right, p = product, e = expected)
        {
            FortranKernel.Simd.MultiplyMatrices<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared);
            FortranKernel.Scalar.MultiplyMatrices<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, e, rows, columns, shared);
        }

        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
    }
}
