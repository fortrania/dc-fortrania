using System.Numerics;
using System.Runtime.InteropServices;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The kernel's SIMD backend against its scalar backend, under each
/// arithmetic built, bit for bit: on each of its paths, the tiles reading
/// the matrices where they lie and the micro-kernels over packed panels of
/// either kind of vector, whatever the platform has; at every size around
/// the width of the processor's vectors, around the kernel's blocks and
/// around its tiles, with columns further apart than their rows need, and
/// with values that are no number, infinite, or zeros of either sign. And
/// what a dispatch gives where there is nothing to do.
/// </summary>
public unsafe class FortranKernelTests
{
    // Each way the SIMD backend can take a product: as its entry chooses,
    // by tiles over the matrices where they lie, or by micro-kernels over
    // packed panels, of each kind of vector.
    private static readonly string[] Paths = ["entry", "small-512", "small-256", "small-128", "wide-512", "wide-256", "wide-128", "tiled-512", "tiled-256", "packed-512", "packed-256", "packed-128"];

    // Rows, columns, shared, and how much further apart than they need the
    // columns of the first matrix and of the second lie.
    private static readonly int[][] ShapeList =
    [
        [0, 3, 4, 0, 0],
        [3, 0, 4, 0, 0],
        [3, 4, 0, 0, 0],
        [1, 1, 1, 0, 0],
        [7, 5, 3, 0, 0],
        [8, 4, 16, 0, 0],
        [9, 9, 9, 2, 1],
        [17, 6, 33, 0, 0],
        [31, 7, 130, 5, 3],
        [33, 7, 300, 0, 0],
        [48, 6, 128, 0, 0],
        [64, 4, 128, 0, 0],
        [65, 5, 129, 0, 0],
        [67, 13, 129, 1, 2],
        [100, 17, 200, 0, 0],
        [257, 9, 7, 1, 0],
        [300, 13, 260, 0, 4],
        [1, 40, 50, 6, 0],
        [40, 1, 50, 0, 0],
        [520, 3, 70, 1, 0],
        [9, 4100, 3, 0, 0],

        // One column, which the plain loops take four vectors of rows
        // at a time: rows that fill no vector, fewer vectors than four,
        // more, and a column left over after four.
        [16, 1, 16, 0, 0],
        [12, 1, 20, 1, 0],
        [3, 1, 5, 0, 0],
        [35, 5, 9, 0, 2],
    ];

    // Each way a thin product has a routine of its own: a column by a
    // row in each kind of vector, and one row with each sum from end to
    // end; and as the entry chooses.
    private static readonly string[] ThinPaths = ["entry", "column-512", "column-256", "column-128", "row"];

    // Thin products: a column by a row, with rows that fill no vector and
    // values of the row apart; and one row, its elements together and
    // apart, with columns that make a group of eight and of four and that
    // make neither, one column, and no element at all.
    private static readonly int[][] ThinShapeList =
    [
        [1, 1, 1, 0, 0],
        [5, 7, 1, 0, 2],
        [64, 64, 1, 0, 0],
        [37, 9, 1, 3, 1],
        [130, 3, 1, 0, 0],
        [0, 4, 1, 0, 0],
        [4, 0, 1, 0, 0],
        [1, 1, 64, 0, 0],
        [1, 3, 20, 2, 0],
        [1, 8, 9, 0, 1],
        [1, 13, 70, 5, 3],
        [1, 64, 64, 0, 0],
        [1, 12, 33, 0, 0],
        [1, 4, 7, 1, 0],
        [1, 2, 11, 0, 2],
        [1, 5, 0, 0, 0],
        [1, 0, 5, 0, 0],
    ];

    public static TheoryData<int, int, int, int, int, string> Shapes
    {
        get
        {
            var data = new TheoryData<int, int, int, int, int, string>();
            foreach (var shape in ShapeList)
            {
                foreach (var path in Paths)
                {
                    data.Add(shape[0], shape[1], shape[2], shape[3], shape[4], path);
                }
            }

            return data;
        }
    }

    public static TheoryData<string> EachPath => new(Paths);

    public static TheoryData<int, int, int, int, int, string> ThinShapes
    {
        get
        {
            var data = new TheoryData<int, int, int, int, int, string>();
            foreach (var shape in ThinShapeList)
            {
                foreach (var path in ThinPaths)
                {
                    if (IsTakenBy(path, shape[0], shape[2]))
                    {
                        data.Add(shape[0], shape[1], shape[2], shape[3], shape[4], path);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void MultiplyMatrices_WhenGivenRealsOfDoublePrecision_ShouldGiveTheScalarProductsBits(int rows, int columns, int shared, int leftGap, int rightGap, string path)
    {
        // Arrange: values over thirty powers of two either way, so that a
        // sum taken in any other order comes to other bits.
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<double, StrictArithmetic<double>>(rows, columns, shared, leftGap, rightGap, path, () => (random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-30, 31)));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void MultiplyMatrices_WhenGivenRealsOfSinglePrecision_ShouldGiveTheScalarProductsBits(int rows, int columns, int shared, int leftGap, int rightGap, string path)
    {
        // Arrange
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<float, StrictArithmetic<float>>(rows, columns, shared, leftGap, rightGap, path, () => (float)((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-20, 21))));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void MultiplyMatrices_WhenGivenIntegers_ShouldGiveTheScalarProduct(int rows, int columns, int shared, int leftGap, int rightGap, string path)
    {
        // Arrange: large enough that sums wrap past the type's range.
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<int, StrictArithmetic<int>>(rows, columns, shared, leftGap, rightGap, path, () => random.Next(-100_000, 100_000));
    }

    [Theory]
    [MemberData(nameof(EachPath))]
    public void MultiplyMatrices_WhenGivenValuesThatAreNoNumberInfiniteOrZero_ShouldGiveTheScalarProductsBits(string path)
    {
        // Arrange
        double[] special = [double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0.0, -0.0, double.Epsilon, -double.MaxValue, 1.0, -1.0];
        var random = new Random(7);

        // Act & Assert
        AssertSameAsScalar<double, StrictArithmetic<double>>(53, 7, 150, 1, 1, path, () => special[random.Next(special.Length)]);
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void MultiplyMatrices_WhenFusedGivenRealsOfDoublePrecision_ShouldGiveTheScalarProductsBits(int rows, int columns, int shared, int leftGap, int rightGap, string path)
    {
        // Arrange
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<double, FusedArithmetic<double>>(rows, columns, shared, leftGap, rightGap, path, () => (random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-30, 31)));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void MultiplyMatrices_WhenFusedGivenRealsOfSinglePrecision_ShouldGiveTheScalarProductsBits(int rows, int columns, int shared, int leftGap, int rightGap, string path)
    {
        // Arrange
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<float, FusedArithmetic<float>>(rows, columns, shared, leftGap, rightGap, path, () => (float)((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-20, 21))));
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void MultiplyMatrices_WhenFusedGivenIntegers_ShouldGiveTheScalarProduct(int rows, int columns, int shared, int leftGap, int rightGap, string path)
    {
        // Arrange: the kernel takes integers by strict arithmetic whatever
        // the process chose, and fused arithmetic of them is the same.
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<int, FusedArithmetic<int>>(rows, columns, shared, leftGap, rightGap, path, () => random.Next(-100_000, 100_000));
    }

    [Theory]
    [MemberData(nameof(EachPath))]
    public void MultiplyMatrices_WhenFusedGivenValuesThatAreNoNumberInfiniteOrZero_ShouldGiveTheScalarProductsBits(string path)
    {
        // Arrange: a shared dimension of several parts, so that the parts'
        // sums meet values of every kind too.
        double[] special = [double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0.0, -0.0, double.Epsilon, -double.MaxValue, 1.0, -1.0];
        var random = new Random(7);

        // Act & Assert
        AssertSameAsScalar<double, FusedArithmetic<double>>(53, 7, 300, 1, 1, path, () => special[random.Next(special.Length)]);
    }

    [Fact]
    public void MultiplyMatrices_WhenFused_ShouldRoundAProductAndItsSumOnce()
    {
        // Arrange: each element is 1 * -1 + a * b, where a * b is one less
        // 2^-60, which rounds to one alone, so that two roundings give zero
        // and one gives -2^-60. Twenty rows take vectors and single
        // elements both.
        const int Rows = 20;
        var a = 1 + Math.Pow(2, -30);
        var b = 1 - Math.Pow(2, -30);
        var left = new double[Rows * 2];
        Array.Fill(left, 1.0, 0, Rows);
        Array.Fill(left, a, Rows, Rows);
        double[] right = [-1.0, b];
        var strict = new double[Rows];
        var fused = new double[Rows];
        var fusedScalar = new double[Rows];

        // Act
        fixed (double* l = left, r = right, s = strict, f = fused, g = fusedScalar)
        {
            MatrixProductKernel.Simd.MultiplyMatrices<double, StrictArithmetic<double>>(l, Rows, r, 2, s, Rows, 1, 2, FortranContextOptionsExtensions.MaxVectorBitWidth, null);
            MatrixProductKernel.Simd.MultiplyMatrices<double, FusedArithmetic<double>>(l, Rows, r, 2, f, Rows, 1, 2, FortranContextOptionsExtensions.MaxVectorBitWidth, null);
            MatrixProductKernel.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(l, Rows, r, 2, g, Rows, 1, 2);
        }

        // Assert
        strict.ShouldAllBe(element => element == 0.0);
        fused.ShouldAllBe(element => element == -Math.Pow(2, -60));
        fusedScalar.ShouldAllBe(element => element == -Math.Pow(2, -60));
    }

    [Theory]
    [MemberData(nameof(ThinShapes))]
    public void MultiplyMatrices_WhenTheProductIsThin_ShouldGiveTheScalarProductsBits(int rows, int columns, int shared, int leftGap, int rightGap, string path)
    {
        // Arrange
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<double, StrictArithmetic<double>>(rows, columns, shared, leftGap, rightGap, path, () => (random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-30, 31)));
        AssertSameAsScalar<float, StrictArithmetic<float>>(rows, columns, shared, leftGap, rightGap, path, () => (float)((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-20, 21))));
        AssertSameAsScalar<int, StrictArithmetic<int>>(rows, columns, shared, leftGap, rightGap, path, () => random.Next(-100_000, 100_000));
    }

    [Theory]
    [MemberData(nameof(ThinShapes))]
    public void MultiplyMatrices_WhenFusedAndTheProductIsThin_ShouldGiveTheScalarProductsBits(int rows, int columns, int shared, int leftGap, int rightGap, string path)
    {
        // Arrange
        var random = new Random(rows + (31 * columns) + (961 * shared));

        // Act & Assert
        AssertSameAsScalar<double, FusedArithmetic<double>>(rows, columns, shared, leftGap, rightGap, path, () => (random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-30, 31)));
        AssertSameAsScalar<float, FusedArithmetic<float>>(rows, columns, shared, leftGap, rightGap, path, () => (float)((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-20, 21))));
    }

    [Theory]
    [InlineData(37, 9, 1, "entry")]
    [InlineData(37, 9, 1, "column-512")]
    [InlineData(37, 9, 1, "column-256")]
    [InlineData(37, 9, 1, "column-128")]
    [InlineData(1, 13, 70, "entry")]
    [InlineData(1, 13, 70, "row")]
    public void MultiplyMatrices_WhenTheProductIsThinOfValuesThatAreNoNumberInfiniteZeroOrTooSmallToHold_ShouldGiveTheScalarProductsBits(int rows, int columns, int shared, string path)
    {
        // Arrange: among them products too small to hold, which round to
        // a zero of their own sign where the arithmetic is fused and to
        // the zero they are added to where it is not.
        double[] special = [double.NaN, double.PositiveInfinity, double.NegativeInfinity, 0.0, -0.0, double.Epsilon, -double.Epsilon, 0.5, -0.5, 1e-200, -1e-200, -double.MaxValue, 1.0, -1.0];
        var random = new Random(7);

        // Act & Assert
        AssertSameAsScalar<double, StrictArithmetic<double>>(rows, columns, shared, 1, 1, path, () => special[random.Next(special.Length)]);
        AssertSameAsScalar<double, FusedArithmetic<double>>(rows, columns, shared, 1, 1, path, () => special[random.Next(special.Length)]);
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
            MatrixProductKernel.MultiplyMatrices(MatrixProductKernel.PlanMultiplyMatrices<double>(FortranContextOptionsExtensions.OfProcess, 2, 3, 0), l, 2, r, 0, p, 2, 3, 0, null);
        }

        // Assert
        product.ShouldAllBe(element => element == 0.0);
    }

    // Whether a product of these sizes is one a thin path's routine takes.
    private static bool IsTakenBy(string path, int rows, int shared) =>
        path switch
        {
            "entry" => true,
            "row" => rows == 1,
            _ => shared == 1,
        };

    // The product of the SIMD backend, by the path given, and the scalar
    // backend's, under one arithmetic, of two matrices filled by what is
    // given, the bytes of the two compared. The SIMD backend is called
    // whether or not the platform has vectors, which then works them one
    // element at a time.
    private static void AssertSameAsScalar<T, TArithmetic>(int rows, int columns, int shared, int leftGap, int rightGap, string path, Func<T> next)
        where T : unmanaged, INumber<T>
        where TArithmetic : struct, IKernelArithmetic<T>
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

        // The workspace the packed routines want, the caller's to bring;
        // filled with what no product holds, since they keep nothing of it.
        var bytes = Math.Max(MatrixProductKernel.Simd.PlanStrict<T>(rows, columns, shared, FortranContextOptionsExtensions.MaxVectorBitWidth).WorkspaceBytes, MatrixProductKernel.Simd.GetPackedWorkspaceBytes<T>(rows, columns, shared));
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(bytes, 1), 64);
        new Span<byte>(workspace, (int)bytes).Fill(0xA5);
        var product = new T[Math.Max(1, rows * columns)];
        var expected = new T[product.Length];
        fixed (T* l = left, r = right, p = product, e = expected)
        {
            switch (path)
            {
                case "entry":
                    MatrixProductKernel.Simd.MultiplyMatrices<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared, FortranContextOptionsExtensions.MaxVectorBitWidth, workspace);
                    break;
                case "small-512" or "small-256" or "small-128":
                    // One sum from end to end, the order nobody set, is the textbook's.
                    MatrixProductKernel.Simd.MultiplyOrderedSmall<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared, default, Enum.Parse<MicroKernelShape.VectorKind>("Bits" + path["small-".Length..]), false);
                    break;
                case "wide-512" or "wide-256" or "wide-128":
                    // The same with eight sums under way, whatever
                    // registers the processor has.
                    MatrixProductKernel.Simd.MultiplyOrderedSmall<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared, default, Enum.Parse<MicroKernelShape.VectorKind>("Bits" + path["wide-".Length..]), true);
                    break;
                case "tiled-512" or "tiled-256":
                    MatrixProductKernel.Simd.MultiplyTiled<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, rows, columns, shared, path == "tiled-512" ? MicroKernelShape.VectorKind.Bits512 : MicroKernelShape.VectorKind.Bits256);
                    break;
                case "column-512" or "column-256" or "column-128":
                    MatrixProductKernel.Simd.MultiplyColumnByRow<T, TArithmetic>(l, r, rightColumnStride, p, rows, columns, Enum.Parse<MicroKernelShape.VectorKind>("Bits" + path["column-".Length..]));
                    break;
                case "row":
                    MatrixProductKernel.Simd.MultiplyRowInOrder<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, p, columns, shared, Math.Max(shared, 1));
                    break;
                case "packed-512":
                    MatrixProductKernel.Simd.MultiplyPacked<T, TArithmetic>(l, 1, leftColumnStride, r, 1, rightColumnStride, p, rows, columns, shared, MicroKernelShape.VectorKind.Bits512, workspace);
                    break;
                default:
                    MatrixProductKernel.Simd.MultiplyPacked<T, TArithmetic>(l, 1, leftColumnStride, r, 1, rightColumnStride, p, rows, columns, shared, path == "packed-256" ? MicroKernelShape.VectorKind.Bits256 : MicroKernelShape.VectorKind.Bits128, workspace);
                    break;
            }

            MatrixProductKernel.Scalar.MultiplyMatrices<T, TArithmetic>(l, leftColumnStride, r, rightColumnStride, e, rows, columns, shared);
        }

        NativeMemory.AlignedFree(workspace);

        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
    }
}
