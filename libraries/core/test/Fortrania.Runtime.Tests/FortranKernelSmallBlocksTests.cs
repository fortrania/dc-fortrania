using System.Numerics;
using System.Runtime.InteropServices;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Thin products whose sums are of several blocks, which the plain loops
/// take a block at a time: the scalar backend's bits in every kind of
/// vector, what is planned so and what is not, and what is refused.
/// </summary>
public unsafe class FortranKernelSmallBlocksTests
{
    private static readonly (int Rows, int Columns, int Shared)[] Shapes =
    [
        (7, 5, 300), (1, 7, 300), (7, 1, 300), (3, 3, 513), (8, 8, 257), (16, 5, 600), (9, 7, 1000), (32, 32, 300), (2, 6, 512), (17, 9, 258),
    ];

    public static TheoryData<string, bool, string> Ways
    {
        get
        {
            var ways = new TheoryData<string, bool, string>();
            foreach (var vectors in (string[])[nameof(MicroKernelShape.VectorKind.Bits512), nameof(MicroKernelShape.VectorKind.Bits256), nameof(MicroKernelShape.VectorKind.Bits128)])
            {
                foreach (var code in (string[])["P128.k256", "P128.k256.c8", "P8.k64", "P4.k10", "T16-64.k256", "C8.k256", "P300.k256"])
                {
                    ways.Add(vectors, false, code);
                    ways.Add(vectors, true, code);
                }
            }

            return ways;
        }
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public void MultiplyOrderedSmall_WhenTheSumsAreOfSeveralBlocks_ShouldGiveTheScalarBackendsBits(string vectors, bool usePairsOfRows, string code)
    {
        // Arrange
        var kind = Enum.Parse<MicroKernelShape.VectorKind>(vectors);
        var order = SummationOrder.Parse(code);
        foreach (var (rows, columns, shared) in Shapes)
        {
            // Blocks whose additions keep their errors are another routine's.
            if (order.IsCompensatedOver(shared))
            {
                continue;
            }

            AssertSameAsScalar<double>(rows, columns, shared, order, kind, usePairsOfRows, 3);
            AssertSameAsScalar<float>(rows, columns, shared, order, kind, usePairsOfRows, 0);
        }
    }

    [Theory]
    [InlineData(7, 5, 300)]
    [InlineData(3, 3, 300)]
    [InlineData(1, 7, 300)]
    [InlineData(7, 1, 300)]
    [InlineData(9, 4, 384)]
    public void PlanMultiplyMatrices_OfAThinProductOfSeveralBlocks_ShouldTakeThePlainLoopsAndGiveTheScalarBackendsBits(int rows, int columns, int shared)
    {
        // Arrange: the default level but one, whose blocks are parts in turn.
        var settings = new KernelOptions(IsFused: true, FusedArithmeticAccuracy.Normal, int.MaxValue);
        var left = MakeValues<double>(rows * shared, 1);
        var right = MakeValues<double>(shared * columns, 2);
        var product = new double[rows * columns];
        var expected = new double[rows * columns];

        // Act
        var plan = MatrixProductKernel.PlanMultiplyMatrices<double>(settings, rows, columns, shared);
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(64, plan.WorkspaceBytes), 64);
        fixed (double* l = left, r = right, p = product, e = expected)
        {
            MatrixProductKernel.MultiplyMatrices(plan, l, rows, r, shared, p, rows, columns, shared, workspace);
            MatrixProductKernel.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(l, rows, r, shared, e, rows, columns, shared, plan.Order);
        }

        NativeMemory.AlignedFree(workspace);

        // Assert: with no vectors, the scalar backend takes it itself.
        plan.Routine.ShouldBe(KernelVectors.HasAny<double>(int.MaxValue) ? MatrixProductRoutine.OrderedSmall : MatrixProductRoutine.OrderedScalar);
        product.ShouldBe(expected);
    }

    [Theory]
    [InlineData(40, 40, 300)]
    [InlineData(1025, 1, 300)]
    public void PlanOrdered_OfSeveralBlocksAndMoreElementsThanTheLoopsKeep_ShouldLeaveItToTheTiles(int rows, int columns, int shared)
    {
        // Arrange
        var order = SummationOrder.Choose(FusedArithmeticAccuracy.Normal, shared);

        // Act
        var plan = MatrixProductKernel.Simd.PlanOrdered<double>(rows, columns, shared, order, int.MaxValue);

        // Assert
        MatrixProductKernel.Simd.IsBlocksOfPartsInTurn(order, rows, columns, shared).ShouldBeFalse();
        plan.Routine.ShouldNotBe(MatrixProductRoutine.OrderedSmall);
    }

    [Theory]
    [InlineData("P128.k256", 7, 5, 300, true)]
    [InlineData("P128.k256", 32, 32, 300, true)]
    [InlineData("P128.k256", 33, 32, 300, false)]
    [InlineData("P128.k256", 7, 5, 256, false)]
    [InlineData("P128", 7, 5, 300, false)]
    [InlineData("T16-64.k256", 7, 5, 300, false)]
    [InlineData("T16-64.k64", 7, 5, 300, true)]
    [InlineData("C8.k256", 7, 5, 300, false)]
    [InlineData("C8.k24", 7, 5, 300, true)]
    public void IsBlocksOfPartsInTurn_ShouldHoldOfSeveralBlocksOfPartsInTurnAndFewElements(string code, int rows, int columns, int shared, bool expected) =>
        MatrixProductKernel.Simd.IsBlocksOfPartsInTurn(SummationOrder.Parse(code), rows, columns, shared).ShouldBe(expected);

    [Fact]
    public void MultiplyOrderedSmall_OfSeveralBlocksAndMoreElementsThanItKeeps_ShouldRefuse()
    {
        // Arrange
        var left = new double[33 * 300];
        var right = new double[300 * 32];
        var product = new double[33 * 32];

        // Act
        var act = () =>
        {
            fixed (double* l = left, r = right, p = product)
            {
                MatrixProductKernel.Simd.MultiplyOrderedSmall<double, FusedArithmetic<double>>(l, 33, r, 300, p, 33, 32, 300, SummationOrder.Parse("P128.k256"), MicroKernelShape.VectorKind.Bits256);
            }
        };

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("order");
    }

    private static void AssertSameAsScalar<T>(int rows, int columns, int shared, SummationOrder order, MicroKernelShape.VectorKind kind, bool usePairsOfRows, int gap)
        where T : unmanaged, INumber<T>
    {
        // A first matrix whose columns lie farther apart than its rows fill, where a gap is given.
        var stride = rows + gap;
        var left = MakeValues<T>(stride * shared, 11);
        var right = MakeValues<T>(shared * columns, 12);
        var product = new T[rows * columns];
        var expected = new T[rows * columns];
        fixed (T* l = left, r = right, p = product, e = expected)
        {
            MatrixProductKernel.Simd.MultiplyOrderedSmall<T, FusedArithmetic<T>>(l, stride, r, shared, p, rows, columns, shared, order, kind, usePairsOfRows);
            MatrixProductKernel.Scalar.MultiplyMatrices<T, FusedArithmetic<T>>(l, stride, r, shared, e, rows, columns, shared, order);
        }

        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue($"{order} over {rows} by {columns} by {shared}, {kind}");
    }

    private static T[] MakeValues<T>(int count, int seed)
        where T : unmanaged, INumber<T>
    {
        var random = new Random(seed);
        var values = new T[count];
        for (var index = 0; index < count; index++)
        {
            // Of many sizes, so that the order of the additions shows in the bits.
            values[index] = T.CreateChecked((random.NextDouble() - 0.5) * Math.ScaleB(1, random.Next(-8, 9)));
        }

        return values;
    }
}
