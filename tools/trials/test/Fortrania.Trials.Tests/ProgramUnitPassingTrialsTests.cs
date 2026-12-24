using Shouldly;

namespace Fortrania.Trials.Tests;

public class ProgramUnitPassingTrialsTests
{
    [Fact]
    public void Candidates_WhenTheyPassTheProgramUnitAnotherWay_ShouldDoTheSameStatements()
    {
        // Arrange
        var asObject = new ProgramUnitPassingTrials();
        var asType = new ProgramUnitPassingTrials();
        var asTypeArgument = new ProgramUnitPassingTrials();

        // Act
        var expected = asObject.PassAnObject();

        // Assert
        expected.ShouldBe(TrialConfig.Repeats / 2);
        asType.PassAType().ShouldBe(expected);
        asTypeArgument.PassATypeArgument().ShouldBe(expected);
        new ProgramUnitPassingTrials().PassATypeArgumentWrittenInLine().ShouldBe(expected);
        new ProgramUnitPassingTrials().PassAnInstanceOfItsClass().ShouldBe(expected);
    }
}
