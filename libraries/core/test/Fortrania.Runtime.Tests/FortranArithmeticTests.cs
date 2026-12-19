using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// How the process's arithmetic is read: the application's setting first,
/// then the environment variable, then strict arithmetic.
/// </summary>
public class FortranArithmeticTests
{
    [Theory]
    [InlineData(null, null, false)]
    [InlineData(null, "1", true)]
    [InlineData(null, "true", true)]
    [InlineData(null, "TRUE", true)]
    [InlineData(null, "0", false)]
    [InlineData(null, "false", false)]
    [InlineData(null, "yes", false)]
    [InlineData(null, "", false)]
    [InlineData(true, null, true)]
    [InlineData(true, "0", true)]
    [InlineData(false, "1", false)]
    public void ShouldFuse_WhenTheSettingAndTheVariableSay_ShouldTakeTheSettingFirst(bool? configured, string? environment, bool expected)
    {
        // Act
        var fused = FortranArithmetic.ShouldFuse(configured, environment);

        // Assert
        fused.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, null, nameof(FusedArithmeticAccuracy.Higher))]
    [InlineData(null, "", nameof(FusedArithmeticAccuracy.Higher))]
    [InlineData(null, "Normal", nameof(FusedArithmeticAccuracy.Normal))]
    [InlineData(null, "high", nameof(FusedArithmeticAccuracy.High))]
    [InlineData(null, "HIGHEST", nameof(FusedArithmeticAccuracy.Highest))]
    [InlineData("Normal", null, nameof(FusedArithmeticAccuracy.Normal))]
    [InlineData("Normal", "Highest", nameof(FusedArithmeticAccuracy.Normal))]
    [InlineData("Higher", "no level", nameof(FusedArithmeticAccuracy.Higher))]
    [InlineData("", "High", nameof(FusedArithmeticAccuracy.High))]
    public void ChooseAccuracy_WhenTheSettingAndTheVariableSay_ShouldTakeTheSettingFirst(string? configured, string? environment, string expected)
    {
        // Act
        var accuracy = FortranArithmetic.ChooseAccuracy(configured, environment);

        // Assert
        accuracy.ShouldBe(Enum.Parse<FusedArithmeticAccuracy>(expected));
    }

    [Theory]
    [InlineData(null, "Low", FortranArithmetic.AccuracyEnvironmentVariableName)]
    [InlineData(null, "1", FortranArithmetic.AccuracyEnvironmentVariableName)]
    [InlineData(null, "-2", FortranArithmetic.AccuracyEnvironmentVariableName)]
    [InlineData(null, "High,Normal", FortranArithmetic.AccuracyEnvironmentVariableName)]
    [InlineData("Hihg", "High", FortranArithmetic.AccuracySettingName)]
    public void ChooseAccuracy_WhenWhatSaysNamesNoLevel_ShouldThrowNamingWhereItWasSaid(string? configured, string? environment, string source)
    {
        // Act & Assert: a level is named and never numbered, and a misspelt one is not taken for the default.
        Should.Throw<InvalidOperationException>(() => FortranArithmetic.ChooseAccuracy(configured, environment)).Message.ShouldContain(source);
    }

    [Fact]
    public void Accuracy_InTheseTests_ShouldBeTheDefault()
    {
        // Act & Assert
        FortranArithmetic.Accuracy.ShouldBe(FusedArithmeticAccuracy.Higher);
    }

    [Fact]
    public void IsFused_InTheseTests_ShouldBeStrictAsTheProjectSetsIt()
    {
        // Act & Assert: the project's runtimeconfig says strict, as for
        // every result set against the reference compiler, and wins over
        // the environment variable.
        FortranArithmetic.IsFused.ShouldBeFalse();
    }
}
