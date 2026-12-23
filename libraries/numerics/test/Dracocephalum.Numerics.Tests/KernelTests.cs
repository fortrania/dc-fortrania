using System.Runtime.InteropServices;
using Dracocephalum.Numerics.Kernels;
using Shouldly;

namespace Dracocephalum.Numerics.Tests;

/// <summary>
/// The kernel as it is entered: made of its options, which it refuses
/// where a kernel cannot keep them, and asked for plans and their products.
/// </summary>
public unsafe class KernelTests
{
    [Fact]
    public void Constructor_ShouldKeepWhatItIsMadeOf()
    {
        // Arrange
        var options = new KernelOptions(ArithmeticAccuracy.High, 256);

        // Act
        var kernel = new Kernel(options);

        // Assert
        kernel.Options.ShouldBe(options);
    }

    [Theory]
    [InlineData(99, 512, "The level of accuracy is none there is.")]
    [InlineData(1, 512, "The level of accuracy is none there is.")]
    [InlineData(-3, 512, "The level of accuracy is none there is.")]
    [InlineData(0, -1, "The most bits a vector may have is no fewer than none.")]
    public void Constructor_WhenTheOptionsAreWhatNoKernelCanKeep_ShouldRefuseThem(int accuracy, int most, string why)
    {
        // Act
        var exception = Should.Throw<ArgumentOutOfRangeException>(() => new Kernel(new KernelOptions((ArithmeticAccuracy)accuracy, most)));

        // Assert
        exception.ParamName.ShouldBe("options");
        exception.Message.ShouldStartWith(why);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(64)]
    [InlineData(int.MaxValue)]
    public void Constructor_WhenNoVectorIsAllowedOrEveryWidth_ShouldTakeIt(int most) =>
        new Kernel(new KernelOptions(ArithmeticAccuracy.Basic, most)).Options.MaxVectorBitWidth.ShouldBe(most);

    [Theory]
    [InlineData(false, nameof(ArithmeticAccuracy.Higher), 512, 7, 5, 300)]
    [InlineData(true, nameof(ArithmeticAccuracy.Medium), 512, 7, 5, 300)]
    [InlineData(true, nameof(ArithmeticAccuracy.Higher), 256, 40, 30, 50)]
    [InlineData(true, nameof(ArithmeticAccuracy.Highest), 128, 9, 9, 9)]
    [InlineData(true, nameof(ArithmeticAccuracy.Medium), 0, 6, 6, 6)]
    public void PlanMultiplyMatrices_ShouldPlanByItsOptions(bool isFused, string level, int most, long rows, long columns, long shared)
    {
        // Arrange
        var options = new KernelOptions(isFused ? Enum.Parse<ArithmeticAccuracy>(level) : ArithmeticAccuracy.Basic, most);

        // Act
        var plan = new Kernel(options).PlanMultiplyMatrices<double>(rows, columns, shared);

        // Assert
        plan.ShouldBe(MatrixProduct.PlanMultiplyMatrices<double>(options, rows, columns, shared));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(-1, 3)]
    public void MultiplyMatrices_ShouldGiveTheScalarBackendsBytesWhereverTheRowsLie(int leftRowStride, int rightRowStride)
    {
        // Arrange: each matrix in an array of more rows, so that its rows can lie apart and backwards.
        const int Rows = 9;
        const int Columns = 6;
        const int Shared = 40;
        var kernel = new Kernel(new KernelOptions(ArithmeticAccuracy.Higher, int.MaxValue));
        var plan = kernel.PlanMultiplyMatrices<double>(Rows, Columns, Shared);
        var leftHeight = ((Rows - 1) * Math.Abs(leftRowStride)) + 1;
        var rightHeight = ((Shared - 1) * Math.Abs(rightRowStride)) + 1;
        var random = new Random(11);
        var left = new double[leftHeight * Shared];
        var right = new double[rightHeight * Columns];
        for (var index = 0; index < left.Length; index++)
        {
            left[index] = random.NextDouble() - 0.5;
        }

        for (var index = 0; index < right.Length; index++)
        {
            right[index] = random.NextDouble() - 0.5;
        }

        var together = new double[Rows * Shared];
        var beside = new double[Shared * Columns];
        var product = new double[Rows * Columns];
        var expected = new double[Rows * Columns];
        var bytes = Kernel.GetWorkspaceBytes<double>(plan, leftRowStride, rightRowStride, Rows, Columns, Shared);
        var workspace = (byte*)NativeMemory.AlignedAlloc((nuint)Math.Max(64, bytes), 64);

        // Act
        fixed (double* l = left, r = right, p = product, t = together, b = beside, e = expected)
        {
            var firstOfLeft = leftRowStride < 0 ? l + ((Rows - 1) * -leftRowStride) : l;
            var firstOfRight = rightRowStride < 0 ? r + ((Shared - 1) * -rightRowStride) : r;
            if (leftRowStride == 1 && rightRowStride == 1)
            {
                Kernel.MultiplyMatrices(plan, firstOfLeft, leftHeight, firstOfRight, rightHeight, p, Rows, Columns, Shared, workspace);
            }
            else
            {
                Kernel.MultiplyMatrices(plan, firstOfLeft, leftRowStride, leftHeight, firstOfRight, rightRowStride, rightHeight, p, Rows, Columns, Shared, workspace);
            }

            for (var step = 0; step < Shared; step++)
            {
                for (var row = 0; row < Rows; row++)
                {
                    t[row + (step * Rows)] = firstOfLeft[(row * leftRowStride) + (step * leftHeight)];
                }
            }

            for (var column = 0; column < Columns; column++)
            {
                for (var step = 0; step < Shared; step++)
                {
                    b[step + (column * Shared)] = firstOfRight[(step * rightRowStride) + (column * rightHeight)];
                }
            }

            MatrixProduct.Scalar.MultiplyMatrices<double, FusedArithmetic<double>>(t, Rows, b, Shared, e, Rows, Columns, Shared, plan.Order);
        }

        NativeMemory.AlignedFree(workspace);

        // Assert
        MemoryMarshal.AsBytes(product.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(expected.AsSpan())).ShouldBeTrue();
    }
}
