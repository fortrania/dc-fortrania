using System.Numerics;
using System.Runtime.InteropServices;
using Dracocephalum.Numerics;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The product of matrices as generated code calls it, on the context:
/// the kernel's product, with the workspace a large one is packed into
/// taken from the context's heap, counted, and kept from one product to
/// the next.
/// </summary>
public unsafe class FortranContextMatrixTests
{
    // Large enough that the kernel packs it, whatever vectors the platform
    // has; and one larger, in the dimension its workspace grows with.
    private static readonly int[] Large = [400, 300, 400];
    private static readonly int[] Larger = [400, 4500, 400];

    [Fact]
    public void MultiplyMatrices_WhenTheProductIsSmall_ShouldTakeNoWorkspace()
    {
        // Arrange
        using var sut = CreateContext();
        var reservedBefore = sut.Heap.ReservedBytes;

        // Act
        var product = Multiply(sut, 7, 5, 9, out var expected);

        // Assert
        product.ShouldBe(expected);
        sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace).ShouldBe(0);
        sut.Heap.ReservedBytes.ShouldBe(reservedBefore);
    }

    [Fact]
    public void MultiplyMatrices_WhenProductsTakeOnePlaceAmongThePlansKept_ShouldGiveEachItsOwnProduct()
    {
        // Arrange: 3 by 3 by 3, 4 by 1 by 4 and 7 by 5 by 9 take one place
        // among the plans a context keeps; and a product of single
        // precision has the sizes of one of double.
        using var sut = CreateContext();
        int[][] shapes = [[3, 3, 3], [4, 1, 4], [3, 3, 3], [7, 5, 9], [2, 7, 9], [7, 5, 9], [4, 1, 4]];
        float[] left = [1, 2, 3, 4, 5, 6, 7, 8, 9];
        float[] right = [9, 8, 7, 6, 5, 4, 3, 2, 1];
        var ofSingle = new float[9];
        var expectedOfSingle = new float[9];

        // Act & Assert
        foreach (var shape in shapes)
        {
            var product = Multiply(sut, shape[0], shape[1], shape[2], out var expected);
            MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
            fixed (float* l = left, r = right, p = ofSingle, e = expectedOfSingle)
            {
                sut.MultiplyMatrices(l, 3, r, 3, p, 3, 3, 3);
                MultiplyAsWritten(l, 3, r, 3, e, 3, 3, 3);
            }

            ofSingle.ShouldBe(expectedOfSingle);
        }
    }

    [Fact]
    public void MultiplyMatrices_WhenTheProductIsLarge_ShouldTakeItsWorkspaceFromTheContextsHeapAndKeepIt()
    {
        // Arrange
        using var sut = CreateContext();
        var wanted = new Kernel(FortranContextOptionsExtensions.OfProcess).PlanMultiplyMatrices<double>(Large[0], Large[1], Large[2]).WorkspaceBytes;
        wanted.ShouldBeGreaterThan(0);

        // Act
        var first = Multiply(sut, Large[0], Large[1], Large[2], out var expected);
        var held = sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace);
        var reserved = sut.Heap.ReservedBytes;
        var second = MultiplyAlone(sut, Large[0], Large[1], Large[2]);

        // Assert: counted as the kernel's, and the same block serves again.
        MemoryMarshal.AsBytes(first.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
        MemoryMarshal.AsBytes(second.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
        held.ShouldBe(wanted);
        sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace).ShouldBe(held);
        sut.Heap.ReservedBytes.ShouldBe(reserved);
    }

    [Fact]
    public void MultiplyMatrices_WhenALargerProductFollows_ShouldReplaceTheWorkspaceByALargerAndGiveTheSmallerBack()
    {
        // Arrange
        using var sut = CreateContext();
        var smaller = new Kernel(FortranContextOptionsExtensions.OfProcess).PlanMultiplyMatrices<double>(Large[0], Large[1], Large[2]).WorkspaceBytes;
        var larger = new Kernel(FortranContextOptionsExtensions.OfProcess).PlanMultiplyMatrices<double>(Larger[0], Larger[1], Larger[2]).WorkspaceBytes;
        larger.ShouldBeGreaterThan(smaller);

        // Act
        MultiplyAlone(sut, Large[0], Large[1], Large[2]);
        var product = Multiply(sut, Larger[0], Larger[1], Larger[2], out var expected);
        var afterLarger = sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace);
        MultiplyAlone(sut, Large[0], Large[1], Large[2]);

        // Assert: one block, the larger, which a smaller product then uses.
        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
        afterLarger.ShouldBe(larger);
        sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace).ShouldBe(larger);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(128)]
    [InlineData(256)]
    [InlineData(512)]
    public void MultiplyMatrices_WhenTheContextSaysTheMostBitsAVectorMayHave_ShouldGiveTheSameBytes(int bits)
    {
        // Arrange
        var options = new FortranContextOptions();
        options.Kernel.MaxVectorBitWidth = bits;
        using var sut = new FortranContext(options, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Act
        var small = Multiply(sut, 7, 5, 9, out var expectedSmall);
        var large = Multiply(sut, Large[0], Large[1], Large[2], out var expectedLarge);

        // Assert: the width changes speed and never a bit.
        MemoryMarshal.AsBytes(small.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expectedSmall.AsSpan())).ShouldBeTrue();
        MemoryMarshal.AsBytes(large.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expectedLarge.AsSpan())).ShouldBeTrue();
    }

    [Fact]
    public void MultiplyMatrices_WhenTheContextTakesNoVectors_ShouldTakeNoWorkspace()
    {
        // Arrange: one element at a time packs nothing.
        var options = new FortranContextOptions();
        options.Kernel.MaxVectorBitWidth = 0;
        using var sut = new FortranContext(options, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Act
        MultiplyAlone(sut, Large[0], Large[1], Large[2]);

        // Assert
        sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace).ShouldBe(0);
    }

    [Theory]
    [InlineData(7, 5, 9)]
    [InlineData(400, 300, 400)]
    public void MultiplyMatrices_WhenRowsLieApart_ShouldGiveTheProductOfCopiesAndCountItsWorkspaceAsTheKernels(int rows, int columns, int shared)
    {
        // Arrange: every other row of the first matrix, and the rows of
        // the second backwards.
        using var sut = CreateContext();
        var random = new Random(rows);
        var left = new double[2 * rows * shared];
        var right = new double[shared * columns];
        var leftTogether = new double[rows * shared];
        var rightTogether = new double[shared * columns];
        for (var index = 0; index < left.Length; index++)
        {
            left[index] = random.NextDouble() - 0.5;
        }

        for (var index = 0; index < right.Length; index++)
        {
            right[index] = random.NextDouble() - 0.5;
        }

        for (var index = 0; index < leftTogether.Length; index++)
        {
            leftTogether[index] = left[2 * index];
        }

        for (var index = 0; index < rightTogether.Length; index++)
        {
            rightTogether[index] = right[(index / shared * shared) + (shared - 1 - (index % shared))];
        }

        var plan = new Kernel(FortranContextOptionsExtensions.OfProcess).PlanMultiplyMatrices<double>(rows, columns, shared);
        var wanted = Kernel.GetWorkspaceBytes<double>(plan, 2, -1, rows, columns, shared);
        var product = new double[rows * columns];
        var expected = new double[rows * columns];

        // Act
        fixed (double* l = left, r = right, lt = leftTogether, rt = rightTogether, p = product, e = expected)
        {
            sut.MultiplyMatrices(l, 2, 2 * rows, r + shared - 1, -1, shared, p, rows, columns, shared);
            MultiplyAsWritten(lt, rows, rt, shared, e, rows, columns, shared);
        }

        // Assert: the context takes what the kernel asks for rows that
        // lie apart, which is no less than the plan's own.
        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
        wanted.ShouldBeGreaterThanOrEqualTo(plan.WorkspaceBytes);
        sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace).ShouldBe(wanted);
    }

    [Fact]
    public void MultiplyMatrices_WhenOneRowIsGivenAStep_ShouldTakeNoWorkspace()
    {
        // Arrange: one row has no next row to lie apart from.
        using var sut = CreateContext();
        double[] left = [1, 2, 3];
        double[] right = [4, 5, 6, 7, 8, 9];
        var product = new double[2];

        // Act
        fixed (double* l = left, r = right, p = product)
        {
            sut.MultiplyMatrices(l, 5, 1, r, 1, 3, p, 1, 2, 3);
        }

        // Assert
        product.ShouldBe([32.0, 50.0]);
        sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace).ShouldBe(0);
    }

    [Fact]
    public void Constructor_WhenTheKernelsOptionsCannotHold_ShouldRefuseTheContext()
    {
        // Arrange
        var fewerThanNone = new FortranContextOptions();
        fewerThanNone.Kernel.MaxVectorBitWidth = -1;
        var noLevel = new FortranContextOptions();
        noLevel.Kernel.ArithmeticAccuracy = (ArithmeticAccuracy)7;

        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => new FortranContext(fewerThanNone, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO()));
        Should.Throw<ArgumentOutOfRangeException>(() => new FortranContext(noLevel, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO()));
    }

    private static FortranContext CreateContext() =>
        new(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

    // The product by the context, and by the scalar backend in strict
    // arithmetic, which these tests' process takes.
    private static double[] Multiply(FortranContext context, int rows, int columns, int shared, out double[] expected) =>
        Multiply(context, rows, columns, shared, isHeldToTheLoop: true, out expected);

    // The product alone, for a test that asks what the context took for
    // it and not what it came to: the loop it would be held to is most of
    // what a large product waits for here.
    private static double[] MultiplyAlone(FortranContext context, int rows, int columns, int shared) =>
        Multiply(context, rows, columns, shared, isHeldToTheLoop: false, out _);

    private static double[] Multiply(FortranContext context, int rows, int columns, int shared, bool isHeldToTheLoop, out double[] expected)
    {
        var random = new Random(rows + columns + shared);
        var left = new double[rows * shared];
        var right = new double[shared * columns];
        for (var index = 0; index < left.Length; index++)
        {
            left[index] = random.NextDouble() - 0.5;
        }

        for (var index = 0; index < right.Length; index++)
        {
            right[index] = random.NextDouble() - 0.5;
        }

        var product = new double[rows * columns];
        expected = new double[rows * columns];
        fixed (double* l = left, r = right, p = product, e = expected)
        {
            context.MultiplyMatrices(l, rows, r, shared, p, rows, columns, shared);
            if (isHeldToTheLoop)
            {
                MultiplyAsWritten(l, rows, r, shared, e, rows, columns, shared);
            }
        }

        return product;
    }

    // The same loop for double precision, written for the type: the one
    // for any type calls an operator of the type for every product and
    // every sum, which a build for debugging writes as calls, and a
    // product of 400 by 4,500 by 400 waited most of a minute for them.
    private static void MultiplyAsWritten(double* left, long leftColumnStride, double* right, long rightColumnStride, double* product, long rows, long columns, long shared)
    {
        for (long column = 0; column < columns; column++)
        {
            var ofColumn = right + (column * rightColumnStride);
            for (long row = 0; row < rows; row++)
            {
                var ofRow = left + row;
                var sum = 0.0;
                for (long step = 0; step < shared; step++)
                {
                    sum += ofRow[step * leftColumnStride] * ofColumn[step];
                }

                product[row + (column * rows)] = sum;
            }
        }
    }

    // The product as the loop written out gives it, which is the kernel's
    // first level: each element's products added in order from nothing,
    // every product and every sum rounded.
    private static void MultiplyAsWritten<T>(T* left, long leftColumnStride, T* right, long rightColumnStride, T* product, long rows, long columns, long shared)
        where T : unmanaged, INumber<T>
    {
        for (long column = 0; column < columns; column++)
        {
            for (long row = 0; row < rows; row++)
            {
                var sum = T.Zero;
                for (long step = 0; step < shared; step++)
                {
                    sum += left[row + (step * leftColumnStride)] * right[step + (column * rightColumnStride)];
                }

                product[row + (column * rows)] = sum;
            }
        }
    }
}
