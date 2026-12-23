using System.Numerics;
using System.Runtime.InteropServices;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The kernel's product of matrices with each element's sum taken in an
/// order: the SIMD backend, by micro-kernels of either kind of vector,
/// against the scalar backend, which is the order's definition, bit for
/// bit; for the orders the levels take and for ragged ones, at sizes
/// around the tiles, the parts, the groups and the blocks, with columns
/// further apart than their rows need, and with values that are no
/// number, infinite, or zeros of either sign.
/// </summary>
public unsafe class FortranKernelOrderedTests
{
    // The orders the levels take, without the compensation that is to
    // come, and others whose lengths divide nothing evenly.
    private static readonly string[] Orders =
    [
        "P128.k256", "P8.k256", "T16-64.k256", "C8.k256",
        "P0", "P5", "P7.k17", "T3-12.k30", "T4-8", "C3.k20", "C1", "C8",

        // Compensated from few blocks, so that sums of these tests are.
        "P7.k17.c3", "T3-12.k30.c2", "C3.k20.c2", "C8.k256.c2", "P128.k256.c8",

        // Every error kept.
        "D2",

        // In lanes: the eight the levels come to, in one block and in
        // several, and other counts, which the scalar backend alone takes.
        "S8", "S8.k256", "S8.k20", "S4", "S16.k64",
    ];

    // Each way the SIMD backend can take a product in an order: by
    // micro-kernels over packed panels or by small tiles over the matrices
    // where they lie, of each kind of vector; by plain loops, where the
    // sum is short enough for its order to allow them; or as its entry
    // chooses.
    private static readonly string[] Vectors = ["Bits512", "Bits256", "Bits128", "InPlaceBits512", "InPlaceBits256", "InPlaceBits128", "InPlacePaddedBits512", "InPlacePaddedBits256", "InPlacePaddedBits128", "SmallBits512", "SmallBits256", "SmallBits128", "SmallWideBits512", "SmallWideBits256", "SmallWideBits128", "StripedBits512", "StripedBits256", "StripedBits128", "StripedPairsBits512", "StripedPairsBits256", "StripedPairsBits128", "Dot2Bits512", "Dot2Bits256", "Row", "Entry"];

    // Rows, columns, shared, and how much further apart than they need the
    // columns of the first matrix and of the second lie.
    private static readonly int[][] ShapeList =
    [
        [1, 1, 1, 0, 0],
        [3, 3, 3, 0, 0],
        [4, 4, 4, 1, 1],
        [8, 8, 8, 0, 0],
        [5, 7, 20, 0, 0],
        [20, 20, 20, 0, 0],
        [13, 9, 24, 2, 0],
        [7, 5, 3, 0, 0],
        [9, 9, 9, 2, 1],
        [16, 14, 8, 0, 0],
        [17, 15, 33, 0, 0],
        [31, 13, 130, 5, 3],
        [32, 28, 256, 0, 0],
        [33, 29, 257, 0, 0],
        [48, 6, 128, 0, 0],
        [65, 5, 129, 0, 0],
        [100, 17, 600, 1, 2],
        [270, 9, 70, 1, 0],
        [1, 40, 50, 6, 0],
        [130, 131, 140, 0, 0],
        [40, 1, 520, 0, 0],
        [9, 4100, 3, 0, 0],

        // One row, its elements together and apart, with columns that
        // make no group of four and products that make no eight; one too
        // long to be copied together; and a column tall enough for two
        // vectors of rows at a time, with products past the last eight.
        [1, 7, 20, 0, 0],
        [1, 6, 64, 0, 3],
        [1, 3, 5000, 2, 1],
        [35, 1, 69, 0, 0],

        // One row of sums that are several parts of an order and no
        // more, with columns that make a group of eight, of four and
        // neither.
        [1, 13, 12, 1, 0],
        [1, 4, 23, 0, 2],

        // The smallest products, whose sums are several parts: one
        // element, one column and one row.
        [1, 1, 12, 0, 0],
        [2, 1, 12, 1, 0],
        [1, 2, 9, 3, 1],

        // A column by a row, where every order of one block gives each
        // element as one product added to zero.
        [9, 6, 1, 0, 1],
        [70, 3, 1, 2, 0],
    ];

    public static TheoryData<int, int, int, int, int, string, string> Cases
    {
        get
        {
            var data = new TheoryData<int, int, int, int, int, string, string>();
            foreach (var shape in ShapeList)
            {
                foreach (var order in Orders)
                {
                    foreach (var vectors in Vectors)
                    {
                        data.Add(shape[0], shape[1], shape[2], shape[3], shape[4], order, vectors);
                    }
                }
            }

            return data;
        }
    }

    public static TheoryData<string> EachOrder => new(Orders);

    public static TheoryData<string, string> OrdersAndVectors
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var order in Orders)
            {
                foreach (var vectors in Vectors)
                {
                    data.Add(order, vectors);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void MultiplyOrdered_WhenFusedGivenRealsOfDoublePrecision_ShouldGiveTheOrdersBits(int rows, int columns, int shared, int leftGap, int rightGap, string order, string vectors)
    {
        // Arrange: values over thirty powers of two either way, so that a
        // sum taken in any other order comes to other bits.
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<double, FusedArithmetic<double>>(rows, columns, shared, leftGap, rightGap, order, vectors, () => (random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-30, 31)));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void MultiplyOrdered_WhenFusedGivenRealsOfSinglePrecision_ShouldGiveTheOrdersBits(int rows, int columns, int shared, int leftGap, int rightGap, string order, string vectors)
    {
        // Arrange
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<float, FusedArithmetic<float>>(rows, columns, shared, leftGap, rightGap, order, vectors, () => (float)((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-20, 21))));
    }

    [Theory]
    [MemberData(nameof(EachOrder))]
    public void MultiplyOrdered_WhenAColumnByARowHasProductsTooSmallToHold_ShouldGiveTheOrdersBits(string order)
    {
        // Arrange: a product too small to hold rounds to a zero of its
        // own sign, which an order keeps or loses by what it adds it to;
        // the routine of a column by a row is taken only for the orders
        // that add it to one zero.
        double[] special = [double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0.0, -0.0, double.Epsilon, -double.Epsilon, 0.5, -0.5, 1e-200, -1e-200, 1.0, -1.0];
        var random = new Random(7);

        // Act & Assert
        AssertSameAsScalar<double, FusedArithmetic<double>>(37, 9, 1, 1, 2, order, "Entry", () => special[random.Next(special.Length)]);
    }

    [Theory]
    [MemberData(nameof(OrdersAndVectors))]
    public void MultiplyOrdered_WhenGivenValuesThatAreNoNumberInfiniteOrZero_ShouldGiveTheOrdersBits(string order, string vectors)
    {
        // Arrange: a shared dimension of several blocks, so that parts,
        // groups and blocks all meet values of every kind.
        double[] special = [double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0.0, -0.0, double.Epsilon, -double.MaxValue, 1.0, -1.0];
        var random = new Random(7);

        // Act & Assert
        AssertSameAsScalar<double, FusedArithmetic<double>>(53, 17, 600, 1, 1, order, vectors, () => special[random.Next(special.Length)]);
    }

    [Theory]
    [InlineData("P128.k256", 256, true)]
    [InlineData("P128.k256", 257, false)]
    [InlineData("P8", 1000, true)]
    [InlineData("T16-64.k256", 64, true)]
    [InlineData("T16-64.k256", 65, false)]
    [InlineData("C8.k256", 24, true)]
    [InlineData("C8.k256", 25, false)]
    [InlineData("C8", 24, true)]
    [InlineData("C4.k8", 9, false)]
    public void IsPartsInTurn_WhenGivenAnOrderAndALength_ShouldSayWhetherTheOrderIsItsPartsOneAfterAnother(string order, int shared, bool expected)
    {
        // Act
        var isPartsInTurn = MatrixProductKernel.Simd.IsPartsInTurn(SummationOrder.Parse(order), shared);

        // Assert: one block, one group of tiers, three parts of a cascade.
        isPartsInTurn.ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, 3, 4)]
    [InlineData(3, 0, 4)]
    public void MultiplyOrdered_WhenTheProductHasNoElement_ShouldWriteNothing(int rows, int columns, int shared)
    {
        // Arrange
        var product = new double[] { 99.0 };
        var left = new double[16];
        var right = new double[16];

        // Act
        fixed (double* l = left, r = right, p = product)
        {
            MatrixProductKernel.Simd.MultiplyMatrices<double, FusedArithmetic<double>>(l, Math.Max(rows, 1), r, shared, p, rows, columns, shared, SummationOrder.Parse("C8.k256"), FortranContextOptionsExtensions.MaxVectorBitWidth, null);
        }

        // Assert
        product[0].ShouldBe(99.0);
    }

    [Theory]
    [InlineData("Bits512")]
    [InlineData("Bits256")]
    [InlineData("Bits128")]
    public void MultiplyOrdered_WhenNothingIsShared_ShouldGiveZeros(string vectors)
    {
        // Arrange
        var product = new double[6];
        Array.Fill(product, 99.0);
        var left = new double[1];
        var right = new double[1];

        // Act
        fixed (double* l = left, r = right, p = product)
        {
            MatrixProductKernel.Simd.MultiplyOrdered<double, FusedArithmetic<double>>(l, 1, 2, r, 1, 0, p, 2, 3, 0, SummationOrder.Parse("T16-64.k256"), Enum.Parse<MicroKernelShape.VectorKind>(vectors), null);
        }

        // Assert
        product.ShouldAllBe(element => element == 0.0);
    }

    [Theory]
    [InlineData(nameof(MicroKernelShape.VectorKind.Bits512))]
    [InlineData(nameof(MicroKernelShape.VectorKind.Bits256))]
    [InlineData(nameof(MicroKernelShape.VectorKind.Bits128))]
    public void MultiplyOrderedSmall_WhenRowsFillNoVector_ShouldReadAndStoreNothingPastThem(string vectors)
    {
        // Arrange: every count of rows up to two vectors and a row, with
        // the first matrix ending where its storage ends, so that a read
        // past its last row is a read of memory that is not the test's;
        // and the product between two values that are to stay.
        var kind = Enum.Parse<MicroKernelShape.VectorKind>(vectors);
        var order = SummationOrder.Parse("P4.k256");
        const int Columns = 5;
        const int Shared = 6;
        const double Guard = 12345.5;
        for (var rows = 1; rows <= 17; rows++)
        {
            var left = (double*)NativeMemory.Alloc((nuint)(rows * Shared * sizeof(double)));
            var right = new double[Shared * Columns];
            var product = new double[(rows * Columns) + 2];
            var expected = new double[rows * Columns];
            var random = new Random(rows);
            for (var index = 0; index < rows * Shared; index++)
            {
                left[index] = random.NextDouble() - 0.5;
            }

            for (var index = 0; index < right.Length; index++)
            {
                right[index] = random.NextDouble() - 0.5;
            }

            product[0] = Guard;
            product[^1] = Guard;

            // Act
            fixed (double* r = right, p = product, e = expected)
            {
                MatrixProductKernel.Simd.MultiplyOrderedSmall<double, FusedArithmetic<double>>(left, rows, r, Shared, p + 1, rows, Columns, Shared, order, kind);
                MatrixProductKernel.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(left, rows, r, Shared, e, rows, Columns, Shared, order);
            }

            NativeMemory.Free(left);

            // Assert
            product[0].ShouldBe(Guard);
            product[^1].ShouldBe(Guard);
            MemoryMarshal.AsBytes(product.AsSpan(1, rows * Columns)).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue($"at {rows} rows");
        }
    }

    [Theory]
    [InlineData("Bits512")]
    [InlineData("InPlaceBits512")]
    [InlineData("Small")]
    [InlineData("Bits512", "D2")]
    public void MultiplyOrdered_WhenTheSumIsCompensated_ShouldRefuseWhatOnlyTheEntryDoes(string path, string code = "P4.k4.c2")
    {
        // Arrange: three blocks of four, compensated from two; or the
        // order that keeps every error.
        var order = SummationOrder.Parse(code);
        var values = new double[64];
        var workspace = stackalloc byte[4096];

        // Act & Assert
        fixed (double* v = values)
        {
            var at = v;
            var room = workspace;
            Should.Throw<ArgumentException>(() =>
            {
                switch (path)
                {
                    case "Bits512":
                        MatrixProductKernel.Simd.MultiplyOrdered<double, FusedArithmetic<double>>(at, 1, 2, at, 1, 12, at + 40, 2, 2, 12, order, MicroKernelShape.VectorKind.Bits512, room);
                        break;
                    case "InPlaceBits512":
                        MatrixProductKernel.Simd.MultiplyOrderedInPlace<double, FusedArithmetic<double>>(at, 2, at, 12, at + 40, 2, 2, 12, order, MicroKernelShape.VectorKind.Bits512);
                        break;
                    default:
                        MatrixProductKernel.Simd.MultiplyOrderedSmall<double, FusedArithmetic<double>>(at, 2, at, 12, at + 40, 2, 2, 12, order, MicroKernelShape.VectorKind.Bits512);
                        break;
                }
            });
        }
    }

    [Theory]
    [InlineData("P2.k2.c2")]
    [InlineData("D2")]
    public void MultiplyMatrices_WhenACompensatedSumIsInfinite_ShouldGiveTheInfinityAndNoNotANumber(string code)
    {
        // Arrange: each two products sum to the largest number, so a later
        // addition overflows, and its rounding error is no number.
        const int Shared = 6;
        var order = SummationOrder.Parse(code);
        var left = new double[Shared];
        var right = new double[Shared];
        Array.Fill(left, double.MaxValue);
        Array.Fill(right, 0.5);
        var product = new double[1];
        var expected = new double[1];
        var bytes = MatrixProductKernel.Simd.PlanOrdered<double>(1, 1, Shared, order, FortranContextOptionsExtensions.MaxVectorBitWidth).WorkspaceBytes;
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(bytes, 1), 64);

        // Act
        fixed (double* l = left, r = right, p = product, e = expected)
        {
            MatrixProductKernel.Simd.MultiplyMatrices<double, FusedArithmetic<double>>(l, 1, r, Shared, p, 1, 1, Shared, order, FortranContextOptionsExtensions.MaxVectorBitWidth, workspace);
            MatrixProductKernel.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(l, 1, r, Shared, e, 1, 1, Shared, order);
        }

        NativeMemory.AlignedFree(workspace);

        // Assert
        product[0].ShouldBe(double.PositiveInfinity);
        expected[0].ShouldBe(double.PositiveInfinity);
    }

    [Theory]
    [InlineData(512, 127, false)]
    [InlineData(512, 128, false)]
    [InlineData(512, 175, false)]
    [InlineData(512, 176, true)]
    [InlineData(256, 127, false)]
    [InlineData(256, 128, true)]
    [InlineData(128, 127, false)]
    [InlineData(128, 128, true)]
    public void PlanOrdered_ShouldPackFromTheVolumeOfItsVectors(int most, long side, bool expected)
    {
        // Arrange: a level whose order the loops take, and one they do not.
        if (!KernelVectors.HasAny<double>(most) || (int)KernelVectors.ChooseKind<double>(most) != most)
        {
            return;
        }

        foreach (var level in (FusedArithmeticAccuracy[])[FusedArithmeticAccuracy.Normal, FusedArithmeticAccuracy.Higher])
        {
            var order = SummationOrder.Choose(level, side, side, (int)side);

            // Act
            var plan = MatrixProductKernel.Simd.PlanOrdered<double>(side, side, side, order, most);

            // Assert
            (plan.Routine == MatrixProductRoutine.OrderedPacked).ShouldBe(expected, $"{level} at {side} a side in vectors of {most} bits");
        }
    }

    [Theory]
    [InlineData(512, 4, 256)]
    [InlineData(512, 2, 128)]
    [InlineData(256, 2, 128)]
    [InlineData(512, 8, 512)]
    [InlineData(512, 6, 512)]
    [InlineData(256, 4, 256)]
    [InlineData(128, 2, 128)]
    public void PlanOrdered_OfRowsThatFillANarrowerVector_ShouldTakeTheNarrower(int most, long rows, int expected)
    {
        // Four doubles fill a vector of 256 bits and half of one of 512:
        // the plan takes the one they fill, and the wider for any other
        // count. Only what the platform has is asked of it.
        if (!KernelVectors.HasAny<double>(most) || (int)KernelVectors.ChooseKind<double>(most) != most)
        {
            return;
        }

        var order = SummationOrder.Choose(FusedArithmeticAccuracy.Normal, rows, 8, 300);

        ((int)MatrixProductKernel.Simd.PlanOrdered<double>(rows, 8, 300, order, most).Vectors).ShouldBe(expected);
    }

    [Theory]
    [InlineData(512, 8, 256)]
    [InlineData(512, 4, 128)]
    [InlineData(512, 16, 512)]
    [InlineData(512, 12, 512)]
    public void PlanOrdered_OfSinglesThatFillANarrowerVector_ShouldTakeTheNarrower(int most, long rows, int expected)
    {
        if (!KernelVectors.HasAny<float>(most) || (int)KernelVectors.ChooseKind<float>(most) != most)
        {
            return;
        }

        var order = SummationOrder.Choose(FusedArithmeticAccuracy.Normal, rows, 8, 300);

        ((int)MatrixProductKernel.Simd.PlanOrdered<float>(rows, 8, 300, order, most).Vectors).ShouldBe(expected);
    }

    [Fact]
    public void MultiplyMatrices_WhenTheOrderIsOneSum_ShouldBeTheSumTakenFromEndToEnd()
    {
        // Arrange: the order nobody set, one sum for each element, which is
        // what fusing alone gives.
        const int Rows = 5;
        const int Columns = 3;
        const int Shared = 40;
        var random = new Random(3);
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

        var product = new double[Rows * Columns];

        // Act
        fixed (double* l = left, r = right, p = product)
        {
            MatrixProductKernel.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(l, Rows, r, Shared, p, Rows, Columns, Shared, default);
        }

        // Assert
        for (var column = 0; column < Columns; column++)
        {
            for (var row = 0; row < Rows; row++)
            {
                var sum = 0.0;
                for (var step = 0; step < Shared; step++)
                {
                    sum = Math.FusedMultiplyAdd(left[row + (step * Rows)], right[step + (column * Shared)], sum);
                }

                product[row + (column * Rows)].ShouldBe(sum);
            }
        }
    }

    // The product of the SIMD backend in an order, by micro-kernels of the
    // kind of vector given, and the scalar backend's in the same order,
    // of two matrices filled by what is given, the bytes of the two
    // compared. The SIMD backend is called whether or not the platform
    // has such vectors, which then works them one element at a time.
    private static void AssertSameAsScalar<T, TArithmetic>(int rows, int columns, int shared, int leftGap, int rightGap, string code, string vectors, Func<T> next)
        where T : unmanaged, INumber<T>
        where TArithmetic : struct, IKernelArithmetic<T>
    {
        var order = SummationOrder.Parse(code);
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

        // Filled beforehand with what no product is: the first block is
        // stored, and nothing of what was there may be left or added to.
        // The workspace the packed routine wants, the caller's to bring;
        // filled with what no product holds, since it keeps nothing of it.
        var bytes = Math.Max(
            MatrixProductKernel.Simd.PlanOrdered<T>(rows, columns, shared, order, FortranContextOptionsExtensions.MaxVectorBitWidth).WorkspaceBytes,
            MicroKernelShape.OrderedTiles.Max(tile => MatrixProductKernel.Simd.GetOrderedWorkspaceBytes<T>(rows, columns, shared, order, tile.Vectors)));
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(bytes, 1), 64);
        new Span<byte>(workspace, (int)bytes).Fill(0xA5);
        var product = new T[Math.Max(1, rows * columns)];
        Array.Fill(product, T.CreateChecked(77));
        var expected = new T[product.Length];
        fixed (T* l = left, r = right, p = product, e = expected)
        {
            // A sum that is compensated is the entry's to take: the routines
            // of one path each add blocks one after another, and refuse it.
            if (vectors.StartsWith("Dot2", StringComparison.Ordinal))
            {
                // The routine of the order that keeps every error, in rows
                // of 512 bits and in the platform's own, for that order alone.
                if (order.Kind != SummationKind.Compensated)
                {
                    NativeMemory.AlignedFree(workspace);
                    return;
                }

                MatrixProductKernel.Simd.MultiplyDot2<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared, Enum.Parse<MicroKernelShape.VectorKind>(vectors["Dot2".Length..]), workspace);
                MatrixProductKernel.Scalar.MultiplyMatrices<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, e, rows, columns, shared, order);
                NativeMemory.AlignedFree(workspace);
                MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
                return;
            }

            if (vectors != "Entry" && (order.Kind == SummationKind.Compensated || order.IsCompensatedOver(shared)))
            {
                NativeMemory.AlignedFree(workspace);
                return;
            }

            // A sum in lanes has a routine of its own, for eight lanes in
            // one block, and the entry for every other; and that routine
            // takes nothing else.
            var isStriped = vectors.StartsWith("Striped", StringComparison.Ordinal);
            if (vectors != "Entry" && (isStriped ? !MatrixProductKernel.Simd.IsEightLanesInOneBlock(order, shared) : order.Kind == SummationKind.Stripes))
            {
                NativeMemory.AlignedFree(workspace);
                return;
            }

            switch (vectors)
            {
                case var small when small.StartsWith("Small", StringComparison.Ordinal):
                    // Only where the order allows it; the entry asks the same.
                    if (!MatrixProductKernel.Simd.IsOneBlock(order, shared))
                    {
                        NativeMemory.AlignedFree(workspace);
                        return;
                    }

                    var isWide = small.StartsWith("SmallWide", StringComparison.Ordinal);
                    MatrixProductKernel.Simd.MultiplyOrderedSmall<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared, order, Enum.Parse<MicroKernelShape.VectorKind>(vectors[(isWide ? "SmallWide" : "Small").Length..]), isWide);
                    break;
                case "Entry":
                    MatrixProductKernel.Simd.MultiplyMatrices<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared, order, FortranContextOptionsExtensions.MaxVectorBitWidth, workspace);
                    break;
                case "Row":
                    // One row, where the order is its parts in turn.
                    if (rows != 1 || !MatrixProductKernel.Simd.IsPartsInTurn(order, shared))
                    {
                        NativeMemory.AlignedFree(workspace);
                        return;
                    }

                    MatrixProductKernel.Simd.MultiplyRowInOrder<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, columns, shared, order.PartLength > 0 ? order.PartLength : Math.Max(shared, 1));
                    break;
                case var striped when striped.StartsWith("Striped", StringComparison.Ordinal):
                    // A column's rows a vector at a time, and two at a
                    // time, whatever registers the processor has.
                    var usePairsOfRows = striped.StartsWith("StripedPairs", StringComparison.Ordinal);
                    MatrixProductKernel.Simd.MultiplyStriped<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared, order, Enum.Parse<MicroKernelShape.VectorKind>(vectors[(usePairsOfRows ? "StripedPairs" : "Striped").Length..]), usePairsOfRows);
                    break;
                case var inPlace when inPlace.StartsWith("InPlace", StringComparison.Ordinal):
                    // The rows that fill no vector under a mask, where the
                    // processor has one, and padded, whatever it has.
                    var isPadded = inPlace.StartsWith("InPlacePadded", StringComparison.Ordinal);
                    MatrixProductKernel.Simd.MultiplyOrderedInPlace<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared, order, Enum.Parse<MicroKernelShape.VectorKind>(vectors[(isPadded ? "InPlacePadded" : "InPlace").Length..]), !isPadded);
                    break;
                default:
                    MatrixProductKernel.Simd.MultiplyOrdered<T, TArithmetic>(l, 1, leftColumnStride, r, 1, rightColumnStride, p, rows, columns, shared, order, Enum.Parse<MicroKernelShape.VectorKind>(vectors), workspace);
                    break;
            }

            MatrixProductKernel.Scalar.MultiplyMatrices<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, e, rows, columns, shared, order);
        }

        NativeMemory.AlignedFree(workspace);

        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
    }
}
