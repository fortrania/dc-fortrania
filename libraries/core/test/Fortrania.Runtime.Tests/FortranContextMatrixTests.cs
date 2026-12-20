using System.Runtime.InteropServices;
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
    public void MultiplyMatrices_WhenTheProductIsLarge_ShouldTakeItsWorkspaceFromTheContextsHeapAndKeepIt()
    {
        // Arrange
        using var sut = CreateContext();
        var wanted = FortranKernel.PlanMultiplyMatrices<double>(FortranKernelSettings.OfProcess, Large[0], Large[1], Large[2]).WorkspaceBytes;
        wanted.ShouldBeGreaterThan(0);

        // Act
        var first = Multiply(sut, Large[0], Large[1], Large[2], out var expected);
        var held = sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace);
        var reserved = sut.Heap.ReservedBytes;
        var second = Multiply(sut, Large[0], Large[1], Large[2], out _);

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
        var smaller = FortranKernel.PlanMultiplyMatrices<double>(FortranKernelSettings.OfProcess, Large[0], Large[1], Large[2]).WorkspaceBytes;
        var larger = FortranKernel.PlanMultiplyMatrices<double>(FortranKernelSettings.OfProcess, Larger[0], Larger[1], Larger[2]).WorkspaceBytes;
        larger.ShouldBeGreaterThan(smaller);

        // Act
        Multiply(sut, Large[0], Large[1], Large[2], out _);
        var product = Multiply(sut, Larger[0], Larger[1], Larger[2], out var expected);
        var afterLarger = sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace);
        Multiply(sut, Large[0], Large[1], Large[2], out _);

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
        Multiply(sut, Large[0], Large[1], Large[2], out _);

        // Assert
        sut.Heap.GetBytes(FortranHeapUsage.KernelWorkspace).ShouldBe(0);
    }

    [Fact]
    public void Constructor_WhenTheKernelsOptionsCannotHold_ShouldRefuseTheContext()
    {
        // Arrange
        var fewerThanNone = new FortranContextOptions();
        fewerThanNone.Kernel.MaxVectorBitWidth = -1;
        var noLevel = new FortranContextOptions();
        noLevel.Kernel.FusedArithmeticAccuracy = (FusedArithmeticAccuracy)7;

        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => new FortranContext(fewerThanNone, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO()));
        Should.Throw<ArgumentOutOfRangeException>(() => new FortranContext(noLevel, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO()));
    }

    private static FortranContext CreateContext() =>
        new(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

    // The product by the context, and by the scalar backend in strict
    // arithmetic, which these tests' process takes.
    private static double[] Multiply(FortranContext context, int rows, int columns, int shared, out double[] expected)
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
            FortranKernel.Scalar.MultiplyMatrices<double, StrictArithmetic<double>>(l, rows, r, shared, e, rows, columns, shared);
        }

        return product;
    }
}
