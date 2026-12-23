using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// What a context's kernel works by: the host's where its options give
/// one and the process's otherwise, and that the planner follows it, the
/// level to its order and the most bits of a vector to the routine.
/// </summary>
public class FortranKernelSettingsTests
{
    [Fact]
    public void From_WhenTheOptionsSayNothing_ShouldGiveWhatTheProcessSays()
    {
        // Act
        var settings = FortranKernelConfiguration.From(new FortranContextOptions.KernelOptions());

        // Assert
        settings.ShouldBe(FortranKernelConfiguration.OfProcess);
        settings.ShouldBe(new FortranKernelSettings(FortranArithmetic.IsFused, FortranArithmetic.Accuracy, FortranKernelConfiguration.MaxVectorBitWidth));
    }

    [Fact]
    public void From_WhenTheOptionsSay_ShouldTakeTheirsAndLeaveTheArithmeticTheProcesss()
    {
        // Arrange
        var options = new FortranContextOptions.KernelOptions { FusedArithmeticAccuracy = FusedArithmeticAccuracy.Normal, MaxVectorBitWidth = 256 };

        // Act
        var settings = FortranKernelConfiguration.From(options);

        // Assert
        settings.ShouldBe(new FortranKernelSettings(FortranArithmetic.IsFused, FusedArithmeticAccuracy.Normal, 256));
    }

    [Theory]
    [InlineData(nameof(FusedArithmeticAccuracy.Normal), "P128.k256.c8", nameof(MatrixProductRoutine.OrderedInPlace), nameof(MatrixProductRoutine.OrderedSmall))]
    [InlineData(nameof(FusedArithmeticAccuracy.High), "T16-64.k256.c8", nameof(MatrixProductRoutine.OrderedInPlace), nameof(MatrixProductRoutine.OrderedInPlace))]
    [InlineData(nameof(FusedArithmeticAccuracy.Higher), "C8.k256.c8", nameof(MatrixProductRoutine.OrderedInPlace), nameof(MatrixProductRoutine.OrderedInPlace))]
    [InlineData(nameof(FusedArithmeticAccuracy.Highest), "D2", nameof(MatrixProductRoutine.Dot2), nameof(MatrixProductRoutine.Dot2))]
    public void PlanMultiplyMatrices_WhenTheSettingsNameALevel_ShouldPlanItsOrder(string level, string code, string routine, string routineWithThirtyTwoRegisters)
    {
        // Arrange: fused, whatever this process takes.
        var settings = new FortranKernelSettings(IsFused: true, Enum.Parse<FusedArithmeticAccuracy>(level), int.MaxValue);

        // Act
        var plan = FortranKernel.PlanMultiplyMatrices<double>(settings, 60, 50, 100);

        // Assert: the order is the level's on every processor; the
        // routine goes by the processor's registers too, where the order
        // is its parts in turn, and changes no bit.
        plan.Order.ShouldBe(SummationOrder.Parse(code));
        plan.Routine.ShouldBe(Enum.Parse<MatrixProductRoutine>(FortranKernelVectors.HasThirtyTwoRegisters ? routineWithThirtyTwoRegisters : routine));
    }

    [Theory]
    [InlineData(true, nameof(MatrixProductRoutine.OrderedScalar))]
    [InlineData(false, nameof(MatrixProductRoutine.Scalar))]
    public void PlanMultiplyMatrices_WhenTheSettingsAllowNoVector_ShouldPlanTheScalarBackend(bool isFused, string routine)
    {
        // Arrange
        var settings = new FortranKernelSettings(isFused, FusedArithmeticAccuracy.Higher, 127);

        // Act
        var plan = FortranKernel.PlanMultiplyMatrices<double>(settings, 400, 300, 400);

        // Assert
        plan.Routine.ShouldBe(Enum.Parse<MatrixProductRoutine>(routine));
        plan.Vectors.ShouldBe(MicroKernelShape.VectorKind.None);
        plan.WorkspaceBytes.ShouldBe(0);
    }

    [Theory]
    [InlineData(128)]
    [InlineData(256)]
    [InlineData(511)]
    public void PlanMultiplyMatrices_WhenTheSettingsCapAVectorsBits_ShouldPlanVectorsNoWider(int bits)
    {
        // Arrange
        var settings = new FortranKernelSettings(IsFused: true, FusedArithmeticAccuracy.Normal, bits);

        // Act
        var plan = FortranKernel.PlanMultiplyMatrices<double>(settings, 400, 300, 400);

        // Assert: whichever the processor has, and none past the cap.
        if (FortranKernelVectors.HasAny<double>(bits))
        {
            plan.Vectors.ShouldBe(FortranKernelVectors.ChooseKind<double>(bits));
            ((int)plan.Vectors).ShouldBeLessThanOrEqualTo(bits);
        }
    }
}
