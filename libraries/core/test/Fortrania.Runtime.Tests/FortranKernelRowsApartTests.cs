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
    // a sum whose blocks are compensated, and two that are packed, one
    // of them with rows and a column that its tiles leave.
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
        [203, 187, 200],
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
            ? new KernelOptions(IsFused: false, FusedArithmeticAccuracy.Normal, int.MaxValue)
            : new KernelOptions(IsFused: true, Enum.Parse<FusedArithmeticAccuracy>(arithmetic), int.MaxValue);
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
        var settings = new KernelOptions(isFused, FusedArithmeticAccuracy.Higher, bits);

        // Act
        var product = Multiply<double>(settings, 33, 21, 40, 2, 3, 48, out var expected);
        var ofSingle = Multiply<float>(settings, 33, 21, 40, -2, 2, 48, out var expectedOfSingle);

        // Assert
        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
        MemoryMarshal.AsBytes(ofSingle.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expectedOfSingle.AsSpan())).ShouldBeTrue();
    }

    [Theory]
    [InlineData("Bits512", "strict")]
    [InlineData("Bits256", "strict")]
    [InlineData("Bits128", "strict")]
    [InlineData("Bits512", "P128.k256")]
    [InlineData("Bits256", "T16-64.k256")]
    [InlineData("Bits128", "C8.k256")]
    [InlineData("Bits512", "C8.k16")]
    public void MultiplyPacked_WhenRowsLieApart_ShouldGiveTheBytesOfCopies(string vectors, string order)
    {
        // Arrange: rows and columns that the tiles of every width leave,
        // and sums of several blocks; the packed routines of each width,
        // whatever the platform has.
        const int Rows = 45;
        const int Columns = 23;
        const int Shared = 150;
        var kind = Enum.Parse<MicroKernelShape.VectorKind>(vectors);
        var random = new Random(5);
        var left = new double[Rows * Shared];
        var right = new double[Shared * Columns];
        for (var index = 0; index < left.Length; index++)
        {
            left[index] = random.NextDouble() - 0.5;
        }

        for (var index = 0; index < right.Length; index++)
        {
            right[index] = random.NextDouble() - 0.5;
        }

        // Every third row of the first matrix, and the second's backwards
        // and every other; what lies between is no number.
        var leftApart = new double[3 * Rows * Shared];
        var rightApart = new double[2 * Shared * Columns];
        Array.Fill(leftApart, double.NaN);
        Array.Fill(rightApart, double.NaN);
        for (var index = 0; index < left.Length; index++)
        {
            leftApart[3 * index] = left[index];
        }

        for (var index = 0; index < right.Length; index++)
        {
            rightApart[(index / Shared * 2 * Shared) + (2 * (Shared - 1 - (index % Shared)))] = right[index];
        }

        var product = new double[Rows * Columns];
        var expected = new double[Rows * Columns];
        var bytes = order == "strict"
            ? MatrixProductKernel.Simd.GetPackedWorkspaceBytes<double>(Rows, Columns, Shared)
            : MatrixProductKernel.Simd.GetOrderedWorkspaceBytes<double>(Rows, Columns, Shared, SummationOrder.Parse(order), kind);
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)bytes, 64);

        // Act
        try
        {
            fixed (double* l = left, r = right, la = leftApart, ra = rightApart, p = product, e = expected)
            {
                if (order == "strict")
                {
                    MatrixProductKernel.Simd.MultiplyPacked<double, StrictArithmetic<double>>(l, 1, Rows, r, 1, Shared, e, Rows, Columns, Shared, kind, workspace);
                    MatrixProductKernel.Simd.MultiplyPacked<double, StrictArithmetic<double>>(la, 3, 3 * Rows, ra + (2 * (Shared - 1)), -2, 2 * Shared, p, Rows, Columns, Shared, kind, workspace);
                }
                else
                {
                    MatrixProductKernel.Simd.MultiplyOrdered<double, FusedArithmetic<double>>(l, 1, Rows, r, 1, Shared, e, Rows, Columns, Shared, SummationOrder.Parse(order), kind, workspace);
                    MatrixProductKernel.Simd.MultiplyOrdered<double, FusedArithmetic<double>>(la, 3, 3 * Rows, ra + (2 * (Shared - 1)), -2, 2 * Shared, p, Rows, Columns, Shared, SummationOrder.Parse(order), kind, workspace);
                }
            }
        }
        finally
        {
            NativeMemory.AlignedFree(workspace);
        }

        // Assert
        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
    }

    [Theory]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal))]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher))]
    public void MultiplyGathered_WhenALongSumsBlocksArePacked_ShouldGiveTheBytesOfCopies(string level)
    {
        // Arrange: sums of nine blocks, the last a short one, each block
        // large enough to be packed where the vectors are of 512 bits.
        var settings = new KernelOptions(IsFused: true, Enum.Parse<FusedArithmeticAccuracy>(level), int.MaxValue);

        // Act
        var product = Multiply<double>(settings, 170, 170, 2100, 2, -3, 65_536, out var expected);

        // Assert
        MatrixProductKernel.PlanMultiplyMatrices<double>(settings, 170, 170, 2100).Routine.ShouldBeOneOf(MatrixProductRoutine.OrderedCompensated, MatrixProductRoutine.OrderedScalar);
        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
    }

    [Fact]
    public void GetWorkspaceBytes_WhenTheProductIsPacked_ShouldBeThePlans()
    {
        // Arrange: packing reads with the step, and brings nothing
        // together beside.
        var plan = MatrixProductKernel.PlanMultiplyMatrices<double>(FortranContextOptionsExtensions.OfProcess, 3000, 3000, 3000);

        // Act
        var bytes = MatrixProductKernel.GetWorkspaceBytes<double>(plan, 2, 2, 3000, 3000, 3000);

        // Assert
        plan.Routine.ShouldBe(MatrixProductRoutine.Packed);
        bytes.ShouldBe(plan.WorkspaceBytes);
    }

    public static TheoryData<int, int, bool> Runs
    {
        get
        {
            // Every length around the vectors that rows are brought
            // together in, of four, eight and sixteen elements, with
            // the steps that have vectors of their own, and one that
            // has none.
            var data = new TheoryData<int, int, bool>();
            foreach (var length in (int[])[2, 3, 4, 5, 7, 8, 9, 12, 15, 16, 17, 23, 33])
            {
                foreach (var step in (int[])[2, -1, -2, 3])
                {
                    data.Add(length, step, false);
                    data.Add(length, step, true);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void MultiplyGathered_WhenRowsAreEveryOtherOrBackwards_ShouldGiveTheBytesOfCopies(int length, int step, bool isFused)
    {
        // Arrange: as many rows as products in each sum, so that both
        // matrices have runs of the length brought together.
        var settings = new KernelOptions(isFused, FusedArithmeticAccuracy.Normal, int.MaxValue);

        // Act
        var ofDouble = Multiply<double>(settings, length, 3, length, step, step, 65_536, out var expectedOfDouble);
        var ofSingle = Multiply<float>(settings, length, 3, length, step, step, 65_536, out var expectedOfSingle);
        var ofInteger = Multiply<int>(settings, length, 3, length, step, step, 65_536, out var expectedOfInteger);
        var ofLong = Multiply<long>(settings, length, 3, length, step, step, 65_536, out var expectedOfLong);

        // Assert
        MemoryMarshal.AsBytes(ofDouble.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expectedOfDouble.AsSpan())).ShouldBeTrue();
        MemoryMarshal.AsBytes(ofSingle.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expectedOfSingle.AsSpan())).ShouldBeTrue();
        ofInteger.ShouldBe(expectedOfInteger);
        ofLong.ShouldBe(expectedOfLong);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GetWorkspaceBytes_WhenTheProductIsTakenAnElementAtATime_ShouldBeNone(bool isFused)
    {
        // Arrange: the smallest products are read where they lie.
        var settings = new KernelOptions(isFused, FusedArithmeticAccuracy.Normal, int.MaxValue);
        var plan = MatrixProductKernel.PlanMultiplyMatrices<double>(settings, 3, 3, 3);

        // Act
        var bytes = MatrixProductKernel.GetWorkspaceBytes<double>(plan, 2, -3, 3, 3, 3);

        // Assert
        bytes.ShouldBe(0);
    }

    [Fact]
    public void MultiplyGathered_WhenTheElementsAreIntegers_ShouldGiveTheBytesOfCopies()
    {
        // Act
        var product = Multiply<int>(FortranContextOptionsExtensions.OfProcess, 17, 5, 9, 2, -3, 48, out var expected);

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
        var plan = MatrixProductKernel.PlanMultiplyMatrices<double>(FortranContextOptionsExtensions.OfProcess, rows, columns, shared);

        // Act
        var bytes = MatrixProductKernel.GetWorkspaceBytes<double>(plan, leftRowStride, rightRowStride, rows, columns, shared);

        // Assert
        bytes.ShouldBe(plan.WorkspaceBytes);
    }

    [Fact]
    public void GetWorkspaceBytes_WhenTheMatricesAreLarge_ShouldGoByTheBlocksAndNotByTheMatrices()
    {
        // Arrange: the level whose routine packs nothing with a step.
        var settings = new KernelOptions(IsFused: true, FusedArithmeticAccuracy.Highest, int.MaxValue);
        var plan = MatrixProductKernel.PlanMultiplyMatrices<double>(settings, 3000, 3000, 3000);

        // Act
        var bytes = MatrixProductKernel.GetWorkspaceBytes<double>(plan, 2, 2, 3000, 3000, 3000);

        // Assert: a block of each matrix and of the product, half a
        // megabyte each, beside what the plan asks for.
        plan.Routine.ShouldBe(MatrixProductRoutine.Dot2);
        (bytes - plan.WorkspaceBytes).ShouldBeLessThanOrEqualTo(3 * 512 * 1024);
        (bytes - plan.WorkspaceBytes).ShouldBeGreaterThan(0);
    }

    // The product of matrices kept with their rows apart, and of copies
    // with them together by the entry for those. What lies between the
    // rows is no number, and so is what the workspace holds beforehand.
    private static T[] Multiply<T>(KernelOptions settings, int rows, int columns, int shared, int leftRowStride, int rightRowStride, long blockElements, out T[] expected)
        where T : unmanaged, System.Numerics.INumber<T>
    {
        var random = new Random(rows + (3 * columns) + (7 * shared));
        var poison = typeof(T) == typeof(int) || typeof(T) == typeof(long) ? T.CreateChecked(1_000_003) : T.CreateChecked(double.NaN);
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

        var plan = MatrixProductKernel.PlanMultiplyMatrices<T>(settings, rows, columns, shared);
        var bytes = MatrixProductKernel.GetGatheredWorkspaceBytes<T>(plan, leftRowStride, rightRowStride, rows, columns, shared, blockElements);
        bytes.ShouldBeGreaterThanOrEqualTo(plan.WorkspaceBytes);
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(bytes, 1), 64);
        var product = new T[rows * columns];
        expected = new T[rows * columns];
        try
        {
            fixed (T* l = left, r = right, la = leftApart, ra = rightApart, p = product, e = expected)
            {
                new Span<byte>(workspace, (int)bytes).Fill(0xFF);
                MatrixProductKernel.MultiplyMatrices(plan, l, rows, r, shared, e, rows, columns, shared, workspace);
                new Span<byte>(workspace, (int)bytes).Fill(0xFF);
                MatrixProductKernel.MultiplyGathered(plan, la + leftFirst, leftRowStride, leftColumnStride, ra + rightFirst, rightRowStride, rightColumnStride, p, rows, columns, shared, blockElements, workspace);
            }
        }
        finally
        {
            NativeMemory.AlignedFree(workspace);
        }

        return product;
    }
}
