using Dracocephalum.Numerics;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// How the level of the kernel's arithmetic is read for the process: the
/// application's setting first, then the environment variable, and the
/// kernel's own choice where neither says.
/// </summary>
public class FortranContextOptionsExtensionsTests
{
    [Theory]
    [InlineData(null, null, null)]
    [InlineData(null, "", null)]
    [InlineData(null, "Basic", nameof(ArithmeticAccuracy.Basic))]
    [InlineData(null, "Medium", nameof(ArithmeticAccuracy.Medium))]
    [InlineData(null, "high", nameof(ArithmeticAccuracy.High))]
    [InlineData(null, "HIGHEST", nameof(ArithmeticAccuracy.Highest))]
    [InlineData("Medium", null, nameof(ArithmeticAccuracy.Medium))]
    [InlineData("Medium", "Highest", nameof(ArithmeticAccuracy.Medium))]
    [InlineData("Higher", "no level", nameof(ArithmeticAccuracy.Higher))]
    [InlineData("", "High", nameof(ArithmeticAccuracy.High))]
    public void ChooseArithmeticAccuracy_WhenTheSettingAndTheVariableSay_ShouldTakeTheSettingFirstAndNothingWhereNeitherSays(string? configured, string? environment, string? expected)
    {
        // Act
        var accuracy = FortranContextOptionsExtensions.ChooseArithmeticAccuracy(configured, environment);

        // Assert
        accuracy.ShouldBe(expected is null ? null : Enum.Parse<ArithmeticAccuracy>(expected));
    }

    [Theory]
    [InlineData(null, "Low", FortranContextOptionsExtensions.ArithmeticAccuracyEnvironmentVariableName)]
    [InlineData(null, "Normal", FortranContextOptionsExtensions.ArithmeticAccuracyEnvironmentVariableName)]
    [InlineData(null, "Strict", FortranContextOptionsExtensions.ArithmeticAccuracyEnvironmentVariableName)]
    [InlineData(null, "1", FortranContextOptionsExtensions.ArithmeticAccuracyEnvironmentVariableName)]
    [InlineData(null, "0", FortranContextOptionsExtensions.ArithmeticAccuracyEnvironmentVariableName)]
    [InlineData(null, "4", FortranContextOptionsExtensions.ArithmeticAccuracyEnvironmentVariableName)]
    [InlineData(null, "High,Medium", FortranContextOptionsExtensions.ArithmeticAccuracyEnvironmentVariableName)]
    [InlineData("Hihg", "High", FortranContextOptionsExtensions.ArithmeticAccuracySettingName)]
    public void ChooseArithmeticAccuracy_WhenWhatSaysNamesNoLevel_ShouldThrowNamingWhereItWasSaid(string? configured, string? environment, string source)
    {
        // Act & Assert: a level is named and never numbered, the number
        // kept free between two levels among them, and a misspelt one is
        // not taken for the kernel's own.
        Should.Throw<InvalidOperationException>(() => FortranContextOptionsExtensions.ChooseArithmeticAccuracy(configured, environment)).Message.ShouldContain(source);
    }

    [Fact]
    public void ArithmeticAccuracy_InTheseTests_ShouldBeThePlainLoopsAsTheProjectSetsIt()
    {
        // Act & Assert: the project's runtimeconfig names the first level,
        // as for every result set against the reference compiler, and
        // wins over the environment variable.
        FortranContextOptionsExtensions.ArithmeticAccuracy.ShouldBe(ArithmeticAccuracy.Basic);
        FortranContextOptionsExtensions.OfProcess.ArithmeticAccuracy.ShouldBe(ArithmeticAccuracy.Basic);
    }

    [Fact]
    public void ToKernelOptions_ShouldTakeWhatTheOptionsSayAndTheProcesssForTheRest()
    {
        // Arrange
        var unset = new FortranContextOptions.KernelOptions();
        var set = new FortranContextOptions.KernelOptions { ArithmeticAccuracy = ArithmeticAccuracy.Medium, MaxVectorBitWidth = 256 };

        // Act & Assert
        unset.ToKernelOptions().ShouldBe(FortranContextOptionsExtensions.OfProcess);
        set.ToKernelOptions().ShouldBe(new KernelOptions(ArithmeticAccuracy.Medium, 256));
    }

    [Fact]
    public void KernelOptions_WhenNothingIsSaid_ShouldBeTheKernelsOwnChoice()
    {
        // Act & Assert: what a process that names no level is given.
        new KernelOptions().ShouldBe(new KernelOptions(ArithmeticAccuracy.Higher, int.MaxValue));
    }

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
    public void ChooseMaxVectorBitWidth_WhenTheSettingAndTheVariableSay_ShouldTakeTheSettingFirstAndEveryWidthWhereNothingIsSaid(string? configured, string? environment, int expected)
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
    public void ChooseMaxVectorBitWidth_WhenWhatIsSaidCannotBeKept_ShouldThrowNamingWhereItWasSaid(string? configured, string? environment, string source)
    {
        // Act & Assert: no whole number of bits.
        Should.Throw<InvalidOperationException>(() => FortranContextOptionsExtensions.ChooseMaxVectorBitWidth(configured, environment)).Message.ShouldContain(source);
    }

    [Fact]
    public void MaxVectorBitWidth_InTheseTests_ShouldBeEveryWidth()
    {
        // Act & Assert: nothing is said of it here.
        FortranContextOptionsExtensions.MaxVectorBitWidth.ShouldBe(int.MaxValue);
    }
}
