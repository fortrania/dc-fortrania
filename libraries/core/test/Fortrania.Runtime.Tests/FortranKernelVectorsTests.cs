using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Which vectors the kernel takes: how the setting and the variable are
/// read, and that it takes those of 512 bits where the processor has them
/// whatever the platform prefers.
/// </summary>
public class FortranKernelVectorsTests
{
    [Theory]
    [InlineData(null, null, false)]
    [InlineData(null, "", false)]
    [InlineData(null, "Widest", false)]
    [InlineData(null, "preferred", true)]
    [InlineData("Preferred", null, true)]
    [InlineData("Preferred", "Widest", true)]
    [InlineData("Widest", "Preferred", false)]
    [InlineData("", "Preferred", true)]
    public void ShouldKeepToPreferred_WhenTheSettingAndTheVariableSay_ShouldTakeTheSettingFirst(string? configured, string? environment, bool expected)
    {
        // Act
        var isPreferredOnly = FortranKernelVectors.ShouldKeepToPreferred(configured, environment);

        // Assert
        isPreferredOnly.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, "512", FortranKernelVectors.EnvironmentVariableName)]
    [InlineData("Narrow", "Preferred", FortranKernelVectors.SettingName)]
    public void ShouldKeepToPreferred_WhenWhatSaysNamesNeither_ShouldThrowNamingWhereItWasSaid(string? configured, string? environment, string source)
    {
        // Act & Assert
        Should.Throw<InvalidOperationException>(() => FortranKernelVectors.ShouldKeepToPreferred(configured, environment)).Message.ShouldContain(source);
    }

    [Fact]
    public void HasWide_InTheseTests_ShouldFollowTheProcessorAndNotThePreference()
    {
        // Act & Assert: nothing is set here, so the kernel takes vectors
        // of 512 bits wherever the processor has them or the platform uses
        // them, and nowhere else.
        FortranKernelVectors.IsPreferredOnly.ShouldBeFalse();
        FortranKernelVectors.HasWide<double>().ShouldBe(Vector512.IsHardwareAccelerated || Avx512F.IsSupported);
    }
}
