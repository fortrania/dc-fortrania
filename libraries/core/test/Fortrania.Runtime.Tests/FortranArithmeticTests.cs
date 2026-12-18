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

    [Fact]
    public void IsFused_InTheseTests_ShouldBeStrictAsTheProjectSetsIt()
    {
        // Act & Assert: the project's runtimeconfig says strict, as for
        // every result set against the reference compiler, and wins over
        // the environment variable.
        FortranArithmetic.IsFused.ShouldBeFalse();
    }
}
