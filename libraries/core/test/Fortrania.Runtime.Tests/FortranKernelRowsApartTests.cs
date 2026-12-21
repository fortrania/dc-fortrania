using System.Runtime.InteropServices;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The product of matrices whose rows lie apart, as a section with a step
/// has them: the bytes of the same product of copies whose rows lie
/// together, in every arithmetic, whatever the blocks brought together.
/// </summary>
public unsafe class FortranKernelRowsApartTests
{
    // Rows, columns and products summed: the smallest, one element, one
    // column, one row, a column by a row, the plain loops and the tiles,
    // a sum whose blocks are compensated, and one that is packed.
    private static readonly int[][] ShapeList =
    [
        [3, 3, 3],
        [1, 1, 40],
        [5, 1, 16],
        [40, 1, 64],
        [1, 7, 20],
        [9, 6, 1],
        [17, 5, 9],
        [33, 21, 40],
        [6, 5, 2100],
        [200, 180, 200],
    ];

    // How far apart the rows of the first matrix lie, and of the second.
    private static readonly int[][] StrideList = [[2, 1], [1, 3], [-1, 2], [3, -2], [-2, -1]];

    private static readonly string[] Arithmetics = ["strict", nameof(FusedArithmeticAccuracy.Normal), nameof(FusedArithmeticAccuracy.High), nameof(FusedArithmeticAccuracy.Higher), nameof(FusedArithmeticAccuracy.Highest)];

    public static TheoryData<int, int, int, int, int, string> Products
    {
        get
        {
            var data = new TheoryData<int, int, int, int, int, string>();
            foreach (var shape in ShapeList)
            {
                foreach (var stride in StrideList)
                {
                    foreach (var arithmetic in Arithmetics)
                    {
                        data.Add(shape[0], shape[1], shape[2], stride[0], stride[1], arithmetic);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Products))]
    public void MultiplyGathered_WhenRowsLieApart_ShouldGiveTheBytesOfCopiesWhoseRowsLieTogether(int rows, int columns, int shared, int leftRowStride, int rightRowStride, string arithmetic)
    {
        // Arrange: blocks small enough that every shape but the smallest
        // is taken in several, and the blocks the kernel takes of itself.
        var settings = arithmetic == "strict"
            ? new FortranKernelSettings(IsFused: false, FusedArithmeticAccuracy.Normal, int.MaxValue)
            : new FortranKernelSettings(IsFused: true, Enum.Parse<FusedArithmeticAccuracy>(arithmetic), int.MaxValue);
        long[] blocks = [rows * shared > 10_000 ? 4096 : 48, 65_536];

        foreach (var blockElements in blocks)
        {
            // Act
            var product = Multiply<double>(settings, rows, columns, shared, leftRowStride, rightRowStride, blockElements, out var expected);

            // Assert
            MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
        }
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(128, true)]
    [InlineData(256, false)]
    [InlineData(256, true)]
    public void MultiplyGathered_WhenTheVectorsAreNarrowerOrNone_ShouldGiveTheBytesOfCopies(int bits, bool isFused)
    {
        // Arrange
        var settings = new FortranKernelSettings(isFused, FusedArithmeticAccuracy.Higher, bits);

        // Act
        var product = Multiply<double>(settings, 33, 21, 40, 2, 3, 48, out var expected);
        var ofSingle = Multiply<float>(settings, 33, 21, 40, -2, 2, 48, out var expectedOfSingle);

        // Assert
        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
        MemoryMarshal.AsBytes(ofSingle.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expectedOfSingle.AsSpan())).ShouldBeTrue();
    }

    [Fact]
    public void MultiplyGathered_WhenTheElementsAreIntegers_ShouldGiveTheBytesOfCopies()
    {
        // Act
        var product = Multiply<int>(FortranKernelSettings.OfProcess, 17, 5, 9, 2, -3, 48, out var expected);

        // Assert
        product.ShouldBe(expected);
    }

    [Theory]
    [InlineData(1, 1, 7, 5, 9)]
    [InlineData(2, 1, 1, 5, 9)]
    [InlineData(1, 3, 7, 5, 1)]
    [InlineData(2, 3, 0, 5, 9)]
    public void GetWorkspaceBytes_WhenNoRowsLieApart_ShouldBeThePlans(int leftRowStride, int rightRowStride, int rows, int columns, int shared)
    {
        // Arrange: one row has no next row to lie apart from, nor one
        // product in each sum a next row of the second matrix.
        var plan = FortranKernel.PlanMultiplyMatrices<double>(FortranKernelSettings.OfProcess, rows, columns, shared);

        // Act
        var bytes = FortranKernel.GetWorkspaceBytes<double>(plan, leftRowStride, rightRowStride, rows, columns, shared);

        // Assert
        bytes.ShouldBe(plan.WorkspaceBytes);
    }

    [Fact]
    public void GetWorkspaceBytes_WhenTheMatricesAreLarge_ShouldGoByTheBlocksAndNotByTheMatrices()
    {
        // Arrange
        var plan = FortranKernel.PlanMultiplyMatrices<double>(FortranKernelSettings.OfProcess, 3000, 3000, 3000);

        // Act
        var bytes = FortranKernel.GetWorkspaceBytes<double>(plan, 2, 2, 3000, 3000, 3000);

        // Assert: a block of each matrix and of the product, half a
        // megabyte each, beside what the plan asks for.
        (bytes - plan.WorkspaceBytes).ShouldBeLessThanOrEqualTo(3 * 512 * 1024);
        (bytes - plan.WorkspaceBytes).ShouldBeGreaterThan(0);
    }

    // The product of matrices kept with their rows apart, and of copies
    // with them together by the entry for those. What lies between the
    // rows is no number, and so is what the workspace holds beforehand.
    private static T[] Multiply<T>(FortranKernelSettings settings, int rows, int columns, int shared, int leftRowStride, int rightRowStride, long blockElements, out T[] expected)
        where T : unmanaged, System.Numerics.INumber<T>
    {
        var random = new Random(rows + (3 * columns) + (7 * shared));
        var poison = typeof(T) == typeof(int) ? T.CreateChecked(1_000_003) : T.CreateChecked(double.NaN);
        var left = new T[rows * shared];
        var right = new T[shared * columns];
        for (var index = 0; index < left.Length; index++)
        {
            left[index] = T.CreateChecked((random.NextDouble() - 0.5) * 100);
        }

        for (var index = 0; index < right.Length; index++)
        {
            right[index] = T.CreateChecked((random.NextDouble() - 0.5) * 100);
        }

        var leftColumnStride = (rows * Math.Abs(leftRowStride)) + 2;
        var rightColumnStride = (shared * Math.Abs(rightRowStride)) + 1;
        var leftApart = new T[Math.Max(leftColumnStride * shared, 1)];
        var rightApart = new T[Math.Max(rightColumnStride * columns, 1)];
        Array.Fill(leftApart, poison);
        Array.Fill(rightApart, poison);
        var leftFirst = leftRowStride < 0 ? (rows - 1) * -leftRowStride : 0;
        var rightFirst = rightRowStride < 0 ? (shared - 1) * -rightRowStride : 0;
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < shared; column++)
            {
                leftApart[leftFirst + (row * leftRowStride) + (column * leftColumnStride)] = left[row + (column * rows)];
            }
        }

        for (var row = 0; row < shared; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                rightApart[rightFirst + (row * rightRowStride) + (column * rightColumnStride)] = right[row + (column * shared)];
            }
        }

        var plan = FortranKernel.PlanMultiplyMatrices<T>(settings, rows, columns, shared);
        var bytes = FortranKernel.GetGatheredWorkspaceBytes<T>(plan, leftRowStride, rightRowStride, rows, columns, shared, blockElements);
        bytes.ShouldBeGreaterThanOrEqualTo(plan.WorkspaceBytes);
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(bytes, 1), 64);
        var product = new T[rows * columns];
        expected = new T[rows * columns];
        try
        {
            fixed (T* l = left, r = right, la = leftApart, ra = rightApart, p = product, e = expected)
            {
                new Span<byte>(workspace, (int)bytes).Fill(0xFF);
                FortranKernel.MultiplyMatrices(plan, l, rows, r, shared, e, rows, columns, shared, workspace);
                new Span<byte>(workspace, (int)bytes).Fill(0xFF);
                FortranKernel.MultiplyGathered(plan, la + leftFirst, leftRowStride, leftColumnStride, ra + rightFirst, rightRowStride, rightColumnStride, p, rows, columns, shared, blockElements, workspace);
            }
        }
        finally
        {
            NativeMemory.AlignedFree(workspace);
        }

        return product;
    }
}
