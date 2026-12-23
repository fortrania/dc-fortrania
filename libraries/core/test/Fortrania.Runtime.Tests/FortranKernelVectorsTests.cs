using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Which vectors the kernel takes: how the most bits a vector may have is
/// read from the setting and the variable, and that with nothing said it
/// takes those of 512 bits where the processor has them whatever the
/// platform prefers.
/// </summary>
public class FortranKernelVectorsTests
{
    [Theory]
    [InlineData(null, null, int.MaxValue)]
    [InlineData(null, "", int.MaxValue)]
    [InlineData(null, "0", 0)]
    [InlineData(null, "512", 512)]
    [InlineData(null, "1024", 1024)]
    [InlineData(null, "256", 256)]
    [InlineData(null, "384", 384)]
    [InlineData(null, "128", 128)]
    [InlineData(null, "200", 200)]
    [InlineData(null, "64", 64)]
    [InlineData(null, "1", 1)]
    [InlineData("256", "512", 256)]
    [InlineData("", "256", 256)]
    [InlineData("0", "256", 0)]
    public void ChooseMaxBitWidth_WhenTheSettingAndTheVariableSay_ShouldTakeTheSettingFirstAndEveryWidthWhereNothingIsSaid(string? configured, string? environment, int expected)
    {
        // Act
        var bits = FortranContextOptionsExtensions.ChooseMaxVectorBitWidth(configured, environment);

        // Assert
        bits.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, "wide", FortranContextOptionsExtensions.MaxVectorBitWidthEnvironmentVariableName)]
    [InlineData(null, "-1", FortranContextOptionsExtensions.MaxVectorBitWidthEnvironmentVariableName)]
    [InlineData(null, " 256", FortranContextOptionsExtensions.MaxVectorBitWidthEnvironmentVariableName)]
    [InlineData("2.5", "512", FortranContextOptionsExtensions.MaxVectorBitWidthSettingName)]
    public void ChooseMaxBitWidth_WhenWhatIsSaidCannotBeKept_ShouldThrowNamingWhereItWasSaid(string? configured, string? environment, string source)
    {
        // Act & Assert: no whole number of bits.
        Should.Throw<InvalidOperationException>(() => FortranContextOptionsExtensions.ChooseMaxVectorBitWidth(configured, environment)).Message.ShouldContain(source);
    }

    [Fact]
    public void HasWide_InTheseTests_ShouldFollowTheProcessorAndNotThePreference()
    {
        // Act & Assert: nothing is said here, so the kernel takes vectors
        // of 512 bits wherever the processor has them or the platform uses
        // them, and vectors at all wherever the platform has them.
        FortranContextOptionsExtensions.MaxVectorBitWidth.ShouldBe(int.MaxValue);
        FortranKernelVectors.HasWide<double>(int.MaxValue).ShouldBe(Vector512.IsHardwareAccelerated || Avx512F.IsSupported);
        FortranKernelVectors.HasAny<double>(int.MaxValue).ShouldBe(Vector128.IsHardwareAccelerated);
        var narrower = Vector256.IsHardwareAccelerated ? MicroKernelShape.VectorKind.Bits256 : MicroKernelShape.VectorKind.Bits128;
        FortranKernelVectors.ChooseKind<double>(int.MaxValue).ShouldBe(FortranKernelVectors.HasWide<double>(int.MaxValue) ? MicroKernelShape.VectorKind.Bits512 : narrower);
    }
}
