using Shouldly;

namespace Fortrania.Trials.Tests;

public class DiskInquireTrialsTests
{
    [Fact]
    public void Candidates_WhenTheSystemSaysWhichFileANameIs_ShouldAnswerAsTheBaselineDoes()
    {
        // Arrange
        using var benchmarks = new DiskInquireTrials();
        benchmarks.Open();

        // Act
        var there = benchmarks.InquireAboutAFile();
        var once = benchmarks.InquireAboutAFileOnceMore();
        var thereBySystem = benchmarks.InquireAboutAFileKnownBySystem();
        var missing = benchmarks.InquireAboutNoFile();
        var missingBySystem = benchmarks.InquireAboutNoFileKnownBySystem();

        // Assert: no statement fails, and each file is found there or not
        // as often as it is asked of.
        (there, once, thereBySystem).ShouldBe((TrialConfig.Repeats, TrialConfig.Repeats, TrialConfig.Repeats));
        (missing, missingBySystem).ShouldBe((0, 0));
    }
}
