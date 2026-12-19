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
    [InlineData(null, "0", int.MaxValue)]
    [InlineData(null, "512", 512)]
    [InlineData(null, "1024", 1024)]
    [InlineData(null, "256", 256)]
    [InlineData(null, "384", 384)]
    [InlineData(null, "64", 64)]
    [InlineData(null, "1", 1)]
    [InlineData("256", "512", 256)]
    [InlineData("", "256", 256)]
    [InlineData("0", "256", int.MaxValue)]
    public void ChooseMaxBitWidth_WhenTheSettingAndTheVariableSay_ShouldTakeTheSettingFirstAndEveryWidthWhereNothingIsSaid(string? configured, string? environment, int expected)
    {
        // Act: on a platform whose own vectors are of 256 bits.
        var bits = FortranKernelVectors.ChooseMaxBitWidth(configured, environment, 256);

        // Assert
        bits.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, "wide", FortranKernelVectors.EnvironmentVariableName)]
    [InlineData(null, "-1", FortranKernelVectors.EnvironmentVariableName)]
    [InlineData(null, " 256", FortranKernelVectors.EnvironmentVariableName)]
    [InlineData(null, "128", FortranKernelVectors.EnvironmentVariableName)]
    [InlineData("200", "512", FortranKernelVectors.SettingName)]
    public void ChooseMaxBitWidth_WhenWhatIsSaidCannotBeKept_ShouldThrowNamingWhereItWasSaid(string? configured, string? environment, string source)
    {
        // Act & Assert: no number, or a width of a vector narrower than
        // the platform's own 256 bits, which the kernel has no routines for.
        Should.Throw<InvalidOperationException>(() => FortranKernelVectors.ChooseMaxBitWidth(configured, environment, 256)).Message.ShouldContain(source);
    }

    [Fact]
    public void ChooseMaxBitWidth_WhenThePlatformsVectorsAreTheNarrowest_ShouldTakeTheirWidth()
    {
        // Act: where the platform's own vectors are of 128 bits, as on ARM.
        var bits = FortranKernelVectors.ChooseMaxBitWidth(null, "128", 128);

        // Assert
        bits.ShouldBe(128);
    }

    [Fact]
    public void HasWide_InTheseTests_ShouldFollowTheProcessorAndNotThePreference()
    {
        // Act & Assert: nothing is said here, so the kernel takes vectors
        // of 512 bits wherever the processor has them or the platform uses
        // them, and vectors at all wherever the platform has them.
        FortranKernelVectors.MaxBitWidth.ShouldBe(int.MaxValue);
        FortranKernelVectors.HasWide<double>().ShouldBe(Vector512.IsHardwareAccelerated || Avx512F.IsSupported);
        FortranKernelVectors.HasAny<double>().ShouldBe(Vector.IsHardwareAccelerated);
    }
}
