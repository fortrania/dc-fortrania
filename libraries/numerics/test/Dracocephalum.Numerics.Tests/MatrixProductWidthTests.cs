using System.Runtime.InteropServices;
using Dracocephalum.Numerics.Kernels;
using Shouldly;

namespace Dracocephalum.Numerics.Tests;

/// <summary>
/// The most bits a vector may have, as a plan was made with it: that
/// every part of a product keeps to it, and to the workspace the plan
/// asked for, whatever the process would take.
/// </summary>
public unsafe class MatrixProductWidthTests
{
    [Theory]
    [InlineData(256)]
    [InlineData(128)]
    [InlineData(64)]
    [InlineData(int.MaxValue)]
    public void MultiplyMatrices_OfALongSumPlannedInNarrowerVectors_ShouldKeepToItsWorkspaceAndGiveTheScalarBackendsBits(int most)
    {
        // Arrange: sums long enough for their blocks to be added with
        // their errors, each block a product large enough to be packed;
        // the workspace as large as the plan asks, with a guard after it.
        const int Rows = 150;
        const int Columns = 150;
        const int Shared = 2048;
        const int Guard = 4096;
        var settings = new KernelOptions(ArithmeticAccuracy.Medium, most);
        var plan = MatrixProduct.PlanMultiplyMatrices<double>(settings, Rows, Columns, Shared);
        var random = new Random(7);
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
        var expected = new double[Rows * Columns];
        var bytes = (nuint)Math.Max(64, plan.WorkspaceBytes);
        var workspace = (byte*)NativeMemory.AlignedAlloc(bytes + Guard, 64);
        new Span<byte>(workspace + bytes, Guard).Fill(0xA5);

        // Act
        fixed (double* l = left, r = right, p = product, e = expected)
        {
            MatrixProduct.MultiplyMatrices(plan, l, Rows, r, Shared, p, Rows, Columns, Shared, workspace);
            MatrixProduct.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(l, Rows, r, Shared, e, Rows, Columns, Shared, plan.Order);
        }

        var isGuardWhole = new Span<byte>(workspace + bytes, Guard).IndexOfAnyExcept((byte)0xA5) < 0;
        NativeMemory.AlignedFree(workspace);

        // Assert
        isGuardWhole.ShouldBeTrue($"the product wrote past the {plan.WorkspaceBytes} bytes its plan asked for");
        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
    }
}
