using Shouldly;

namespace Fortrania.Benchmarks.Tests;

/// <summary>
/// What the race of the kernel refuses before it measures anything: the
/// measuring itself is no test's, a shared machine's timings meaning
/// nothing.
/// </summary>
public class KernelRaceTests
{
    [Theory]
    [InlineData("--bogus")]
    [InlineData("--save")]
    [InlineData("--against")]
    public void Run_WhenAnArgumentIsNotOneOfItsOwn_ShouldSayHowItIsUsed(string argument)
    {
        // Act
        var outcome = KernelRace.Run([argument], isChild: false);

        // Assert
        outcome.ShouldBe(2);
    }

    [Fact]
    public void Run_WhenNoBuildIsSavedWhereItIsToldToLook_ShouldSaySoAndRaceNothing()
    {
        // Arrange: a folder that holds no runtime.
        var folder = Directory.CreateTempSubdirectory("race");
        try
        {
            // Act
            var outcome = KernelRace.Run(["--against", folder.FullName], isChild: false);

            // Assert
            outcome.ShouldBe(1);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
