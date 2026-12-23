using System.Runtime.InteropServices;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The product of singles with each sum taken in doubles, which is the
/// highest level's for single precision: the bytes of the doubles'
/// product in the plan's order, an element at a time, each rounded to a
/// single; whatever the blocks, the vectors and the steps between rows.
/// </summary>
public unsafe class FortranKernelWidenedTests
{
    // Rows, columns and products summed: the smallest, taken where they
    // lie; one element, one column, one row, a column by a row; rows
    // and columns that fill no vector; a sum of several blocks; and one
    // the doubles' routine packs.
    private static readonly int[][] ShapeList =
    [
        [1, 1, 1],
        [3, 3, 3],
        [4, 4, 4],
        [1, 1, 40],
        [5, 1, 16],
        [40, 1, 64],
        [200, 1, 9],
        [1, 7, 20],
        [9, 6, 1],
        [17, 5, 9],
        [33, 21, 40],
        [6, 5, 2100],
        [131, 67, 130],
    ];

    // How far apart the rows of the first matrix lie, and of the second.
    private static readonly int[][] StrideList = [[1, 1], [2, 1], [1, 3], [-1, 2], [3, -2]];

    public static TheoryData<int, int, int, int, int, int> Products
    {
        get
        {
            var data = new TheoryData<int, int, int, int, int, int>();
            foreach (var shape in ShapeList)
            {
                foreach (var stride in StrideList)
                {
                    foreach (var bits in new[] { int.MaxValue, 256, 128, 0 })
                    {
                        data.Add(shape[0], shape[1], shape[2], stride[0], stride[1], bits);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Products))]
    public void MultiplyWidened_ShouldGiveTheDoublesSumsRoundedOnce(int rows, int columns, int shared, int leftRowStride, int rightRowStride, int bits)
    {
        // Arrange: blocks small enough that all but the smallest shapes
        // are taken in several, and the blocks the kernel takes of itself.
        long[] blocks = [Math.Max(shared, 48), MatrixProductKernel.WidenedBlockElements];

        foreach (var blockElements in blocks)
        {
            // Act
            var product = Multiply(rows, columns, shared, leftRowStride, rightRowStride, bits, blockElements, static (_, _) => { }, out var expected);

            // Assert
            MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
        }
    }

    [Fact]
    public void PlanMultiplyMatrices_OfSinglesAtTheHighestLevel_ShouldSumInDoubles()
    {
        // Arrange
        var settings = new KernelOptions(IsFused: true, FusedArithmeticAccuracy.Highest, int.MaxValue);

        // Act
        var singles = MatrixProductKernel.PlanMultiplyMatrices<float>(settings, 20, 20, 20);
        var doubles = MatrixProductKernel.PlanMultiplyMatrices<double>(settings, 20, 20, 20);
        var lower = MatrixProductKernel.PlanMultiplyMatrices<float>(settings with { Accuracy = FusedArithmeticAccuracy.Higher }, 20, 20, 20);

        // Assert: the doubles keep every rounding error, and no other
        // level of the singles is taken in doubles.
        singles.Routine.ShouldBe(MatrixProductRoutine.Widened);
        singles.Order.ShouldBe(SummationOrder.Choose(FusedArithmeticAccuracy.Normal, 20, 20, 20));
        doubles.Routine.ShouldBe(MatrixProductRoutine.Dot2);
        lower.Routine.ShouldNotBe(MatrixProductRoutine.Widened);
    }

    [Theory]
    [InlineData(3, 3, 3)]
    [InlineData(100, 100, 100)]
    [InlineData(5000, 5000, 8)]
    [InlineData(300_000, 300_000, 1)]
    [InlineData(4096, 4096, 4096)]
    [InlineData(2, 2, 1_000_000)]
    public void PlanWidened_ShouldAskForNoMoreThanItsBlocksWhateverTheProduct(long rows, long columns, long shared)
    {
        // Arrange: three blocks, of each matrix and of the product, none
        // of more elements than a block may have unless one row or one
        // column of a matrix is longer; and what the doubles' routine
        // wants for a block, which is of the blocks' order.
        var block = MatrixProductKernel.WidenedBlockElements * sizeof(double);
        var whole = (rows * shared) + (shared * columns) + (rows * columns);

        // Act
        var bytes = MatrixProductKernel.PlanWidened(hasVectors: true, int.MaxValue, rows, columns, shared, MatrixProductKernel.WidenedBlockElements).WorkspaceBytes;

        // Assert: no more than the blocks allow, and for a small product
        // no more than a few times the product itself.
        bytes.ShouldBeLessThanOrEqualTo(Math.Max(3 * block, 2 * shared * sizeof(double)) + (4 * block));
        bytes.ShouldBeLessThanOrEqualTo((whole * sizeof(double) * 4) + 4096);
    }

    [Fact]
    public void MultiplyMatrices_OfSinglesAtTheHighestLevel_ShouldKeepWhatSinglesLose()
    {
        // Arrange: a sum whose large products cancel, leaving one that
        // a sum taken in singles has long lost.
        float[] left = [4096f, 1f, -4096f];
        float[] right = [4096f, 0.5f, 4096f];
        var product = new float[1];
        var settings = new KernelOptions(IsFused: true, FusedArithmeticAccuracy.Highest, int.MaxValue);
        var plan = MatrixProductKernel.PlanMultiplyMatrices<float>(settings, 1, 1, 3);
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(plan.WorkspaceBytes, 64), 64);

        // Act
        fixed (float* l = left, r = right, p = product)
        {
            MatrixProductKernel.MultiplyMatrices(plan, l, 1, r, 3, p, 1, 1, 3, workspace);
        }

        NativeMemory.AlignedFree(workspace);

        // Assert
        product[0].ShouldBe(0.5f);
    }

    [Theory]
    [InlineData(float.NaN, false)]
    [InlineData(float.PositiveInfinity, false)]
    [InlineData(float.NegativeInfinity, false)]
    [InlineData(3e38f, true)]
    public void MultiplyWidened_OfValuesThatAreNoNumberOrOverflow_ShouldGiveWhatTheDoublesGive(float value, bool isSquared)
    {
        // Arrange and act: the value among the first matrix's, and where
        // it is finite among the second's too, so that their product is
        // past the largest single and a double still holds it.
        var product = Multiply(
            33,
            21,
            40,
            1,
            1,
            int.MaxValue,
            MatrixProductKernel.WidenedBlockElements,
            (left, right) =>
            {
                left[5] = value;
                left[700] = value;
                if (isSquared)
                {
                    right[5 % 40] = value;
                }
            },
            out var expected);

        // Assert
        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
        if (isSquared)
        {
            product.ShouldContain(float.PositiveInfinity);
        }
    }

    // The product by the routine, of matrices whose rows lie so far
    // apart, with something that is no number between the rows and in
    // the workspace; and what it is to be: the doubles' sums in the
    // plan's order, an element at a time, each rounded to a single.
    private static float[] Multiply(int rows, int columns, int shared, int leftRowStride, int rightRowStride, int bits, long blockElements, Action<float[], float[]> change, out float[] expected)
    {
        var random = new Random(rows + (31 * columns) + (977 * shared));
        var leftValues = new float[rows * shared];
        var rightValues = new float[shared * columns];
        for (var index = 0; index < leftValues.Length; index++)
        {
            leftValues[index] = (float)((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-6, 7)));
        }

        for (var index = 0; index < rightValues.Length; index++)
        {
            rightValues[index] = (float)((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-6, 7)));
        }

        change(leftValues, rightValues);

        // The matrices with their rows apart, and backwards where the
        // step is below zero.
        var leftStep = Math.Abs(leftRowStride);
        var rightStep = Math.Abs(rightRowStride);
        var leftApart = new float[rows * leftStep * shared];
        var rightApart = new float[shared * rightStep * columns];
        Array.Fill(leftApart, float.NaN);
        Array.Fill(rightApart, float.NaN);
        for (var column = 0; column < shared; column++)
        {
            for (var row = 0; row < rows; row++)
            {
                var at = leftRowStride > 0 ? row * leftStep : (rows - 1 - row) * leftStep;
                leftApart[at + (column * rows * leftStep)] = leftValues[row + (column * rows)];
            }
        }

        for (var column = 0; column < columns; column++)
        {
            for (var row = 0; row < shared; row++)
            {
                var at = rightRowStride > 0 ? row * rightStep : (shared - 1 - row) * rightStep;
                rightApart[at + (column * shared * rightStep)] = rightValues[row + (column * shared)];
            }
        }

        var hasVectors = KernelVectors.HasAny<double>(bits);
        var plan = MatrixProductKernel.PlanWidened(hasVectors, bits, rows, columns, shared, blockElements);
        var product = new float[rows * columns];
        expected = new float[rows * columns];
        var leftDoubles = Array.ConvertAll(leftValues, static value => (double)value);
        var rightDoubles = Array.ConvertAll(rightValues, static value => (double)value);
        var sums = new double[rows * columns];
        var bytes = Math.Max(plan.WorkspaceBytes, 64);
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)bytes, 64);
        new Span<byte>(workspace, (int)bytes).Fill(0xFF);
        fixed (float* l = leftApart, r = rightApart, p = product)
        {
            var firstOfLeft = leftRowStride > 0 ? l : l + ((rows - 1) * leftStep);
            var firstOfRight = rightRowStride > 0 ? r : r + ((shared - 1) * rightStep);
            MatrixProductKernel.MultiplyWidened(in plan, firstOfLeft, leftRowStride, (long)rows * leftStep, firstOfRight, rightRowStride, (long)shared * rightStep, p, rows, columns, shared, blockElements, workspace);
        }

        NativeMemory.AlignedFree(workspace);
        fixed (double* l = leftDoubles, r = rightDoubles, s = sums)
        {
            MatrixProductKernel.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(l, rows, r, shared, s, rows, columns, shared, plan.Order);
        }

        for (var index = 0; index < sums.Length; index++)
        {
            expected[index] = (float)sums[index];
        }

        return product;
    }
}
