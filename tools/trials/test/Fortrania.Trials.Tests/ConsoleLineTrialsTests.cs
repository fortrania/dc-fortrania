using Shouldly;

namespace Fortrania.Trials.Tests;

public class ConsoleLineTrialsTests
{
    [Fact]
    public void Candidate_WhenItWritesToTheScreen_ShouldGiveTheWriterEveryLineAndItsEnding()
    {
        // Arrange
        using var benchmarks = new ConsoleLineTrials();
        benchmarks.Open();

        // Act
        var toFile = benchmarks.WriteLinesToFile();
        var toScreen = benchmarks.WriteLinesToScreen();

        // Assert: 64 lines of 40 characters, each with a line feed.
        toFile.ShouldBe(0);
        toScreen.ShouldBe(0);
        benchmarks.Written.ShouldBe(64 * 41);
    }
}
