using System.Numerics;
using System.Runtime.InteropServices;
using Dracocephalum.Numerics.Kernels;
using Shouldly;

namespace Dracocephalum.Numerics.Tests;

/// <summary>
/// The copy of a first matrix onto lines of the cache, which the
/// products read where they lie are given where it pays: it moves values
/// and changes no bit, wherever the matrix lay.
/// </summary>
public unsafe class MatrixProductOnLinesTests
{
    public static TheoryData<int, int, int, string, int, int> Products
    {
        get
        {
            // Rows, columns and products summed of shapes a copy is planned
            // for, in the plain loops and in the tiles; then the arithmetic,
            // how far the matrix starts from a line, and how many rows
            // more than its own lie from a column to the next.
            var data = new TheoryData<int, int, int, string, int, int>();
            foreach (var shape in new[] { new[] { 73, 130, 120 }, [100, 128, 90], [64, 140, 130], [150, 160, 150] })
            {
                foreach (var arithmetic in new[] { "strict", nameof(ArithmeticAccuracy.Medium), nameof(ArithmeticAccuracy.Higher) })
                {
                    foreach (var lie in new[] { new[] { 1, 0 }, [0, 0], [3, 5], [0, 8] })
                    {
                        data.Add(shape[0], shape[1], shape[2], arithmetic, lie[0], lie[1]);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Products))]
    public void MultiplyMatrices_WhenTheFirstMatrixIsCopiedOntoLines_ShouldGiveTheScalarBackendsBytes(int rows, int columns, int shared, string arithmetic, int offset, int between)
    {
        // Arrange
        var settings = arithmetic == "strict"
            ? new KernelOptions(ArithmeticAccuracy.Basic, int.MaxValue)
            : new KernelOptions(Enum.Parse<ArithmeticAccuracy>(arithmetic), int.MaxValue);

        foreach (var bits in new[] { int.MaxValue, 256, 128 })
        {
            // Act
            var doubles = Multiply<double>(settings with { MaxVectorBitWidth = bits }, rows, columns, shared, offset, between, out var expectedDoubles, out var hasCopy);
            var singles = Multiply<float>(settings with { MaxVectorBitWidth = bits }, rows, columns, shared, offset, between, out var expectedSingles, out _);

            // Assert: the shapes are read where they lie, and so copied
            // here, but the largest in fused arithmetic in vectors
            // narrower than 512 bits, which packs it and so copies it
            // whatever is done; in vectors of 512 it packs from 176 a side.
            var isWide = KernelVectors.ChooseKind<double>(bits) == MicroKernelShape.VectorKind.Bits512;
            hasCopy.ShouldBe(rows < 150 || arithmetic == "strict" || isWide);
            MemoryMarshal.AsBytes(doubles.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expectedDoubles.AsSpan())).ShouldBeTrue();
            MemoryMarshal.AsBytes(singles.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expectedSingles.AsSpan())).ShouldBeTrue();
        }
    }

    [Theory]
    [InlineData(100, 100, 100, true, true)]
    [InlineData(100, 95, 100, true, false)]
    [InlineData(100, 128, 100, false, true)]
    [InlineData(100, 127, 100, false, false)]
    [InlineData(63, 128, 100, true, false)]
    [InlineData(64, 128, 128, true, true)]
    [InlineData(64, 128, 127, true, false)]
    [InlineData(8, 200, 600, true, false)]
    public void PlanMultiplyMatrices_ShouldPlanACopyWhereItPays(long rows, long columns, long shared, bool isFused, bool expected)
    {
        // Arrange: enough columns for the arithmetic, a column of eight
        // lines and more, and a matrix of twice what the first cache holds.
        var settings = new KernelOptions(isFused ? ArithmeticAccuracy.Medium : ArithmeticAccuracy.Basic, int.MaxValue);
        var hasLineWideVectors = KernelVectors.ChooseKind<double>(int.MaxValue) == MicroKernelShape.VectorKind.Bits512;

        // Act
        var plan = MatrixProduct.PlanMultiplyMatrices<double>(settings, rows, columns, shared);
        var narrower = MatrixProduct.PlanMultiplyMatrices<double>(settings with { MaxVectorBitWidth = 256 }, rows, columns, shared);

        // Assert: and only for vectors that are a line of the cache each.
        plan.Routine.ShouldBeOneOf(MatrixProductRoutine.Small, MatrixProductRoutine.Tiled, MatrixProductRoutine.OrderedSmall, MatrixProductRoutine.OrderedInPlace);
        narrower.WorkspaceBytes.ShouldBe(0);
        expected &= hasLineWideVectors;
        (plan.WorkspaceBytes > 0).ShouldBe(expected);
        if (expected)
        {
            plan.WorkspaceBytes.ShouldBe((rows + 7) / 8 * 8 * shared * sizeof(double));
        }
    }

    // The product as planned, of a first matrix that starts so many
    // elements from a line and has so many rows more than its own from a
    // column to the next, with what is no number between its columns and
    // in the workspace; and what the scalar backend gives of the same.
    private static T[] Multiply<T>(KernelOptions settings, int rows, int columns, int shared, int offset, int between, out T[] expected, out bool hasCopy)
        where T : unmanaged, IBinaryFloatingPointIeee754<T>
    {
        // A copy is planned for vectors of 512 bits alone, which not
        // every machine has: here it is asked of every product read
        // where it lies, so that it is tested whatever the machine.
        var plan = MatrixProduct.PlanMultiplyMatrices<T>(settings, rows, columns, shared);
        hasCopy = plan.Routine is MatrixProductRoutine.Small or MatrixProductRoutine.Tiled or MatrixProductRoutine.OrderedSmall or MatrixProductRoutine.OrderedInPlace;
        if (hasCopy)
        {
            var toALine = 64 / sizeof(T);
            plan = plan with { WorkspaceBytes = (rows + toALine - 1) / toALine * toALine * shared * sizeof(T) };
        }

        var stride = rows + between;
        var random = new Random(rows + (31 * columns) + (977 * shared));
        var held = (T*)NativeMemory.AlignedAlloc((nuint)(((stride * shared) + offset + 16) * sizeof(T)), 64);
        var left = held + offset;
        new Span<T>(held, (stride * shared) + offset + 16).Fill(T.NaN);
        var together = new T[rows * shared];
        for (var column = 0; column < shared; column++)
        {
            for (var row = 0; row < rows; row++)
            {
                together[row + (column * rows)] = left[row + (column * stride)] = T.CreateChecked((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-6, 7)));
            }
        }

        var right = new T[shared * columns];
        for (var index = 0; index < right.Length; index++)
        {
            right[index] = T.CreateChecked((random.NextDouble() - 0.5) * Math.Pow(2, random.Next(-6, 7)));
        }

        var product = new T[rows * columns];
        expected = new T[rows * columns];
        var bytes = Math.Max(plan.WorkspaceBytes, 64);
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)bytes, 64);
        new Span<byte>(workspace, (int)bytes).Fill(0xFF);
        fixed (T* r = right, p = product, e = expected, t = together)
        {
            MatrixProduct.MultiplyMatrices(plan, left, stride, r, shared, p, rows, columns, shared, workspace);
            if (settings.ArithmeticAccuracy != ArithmeticAccuracy.Basic)
            {
                MatrixProduct.Scalar.MultiplyMatrices<T, FusedArithmetic<T>>(t, rows, r, shared, e, rows, columns, shared, plan.Order);
            }
            else
            {
                MatrixProduct.Scalar.MultiplyMatrices<T, StrictArithmetic<T>>(t, rows, r, shared, e, rows, columns, shared);
            }
        }

        NativeMemory.AlignedFree(workspace);
        NativeMemory.AlignedFree(held);
        return product;
    }
}
