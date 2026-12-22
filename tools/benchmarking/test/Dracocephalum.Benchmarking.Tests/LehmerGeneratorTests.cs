using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class LehmerGeneratorTests
{
    [Fact]
    public void Draw_ShouldGiveTheGeneratorsValuesOverItsModulusLessAHalf()
    {
        // Arrange: from one, the values are 48,271 and its square modulo two to the 31st less one.
        var sut = new LehmerGenerator(1);

        // Act
        var first = sut.Draw(isWide: false);
        var second = sut.Draw(isWide: false);

        // Assert
        first.ShouldBe((48271 / 2147483647.0) - 0.5);
        second.ShouldBe((182605794 / 2147483647.0) - 0.5);
    }

    [Fact]
    public void Draw_WhenWide_ShouldTakeASecondValueForAPowerOfTwo()
    {
        // Arrange: the second value, 182,605,794, is 35 modulo 41, so the power is the 15th.
        var sut = new LehmerGenerator(1);

        // Act
        var value = sut.Draw(isWide: true);

        // Assert
        value.ShouldBe(((48271 / 2147483647.0) - 0.5) * 32768);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2147483647)]
    [InlineData(-2147483647)]
    public void Draw_WhenTheSeedIsNoneOfItsRange_ShouldStartFromOne(long seed)
    {
        // Arrange
        var sut = new LehmerGenerator(seed);
        var fromOne = new LehmerGenerator(1);

        // Act & Assert
        sut.Draw(isWide: false).ShouldBe(fromOne.Draw(isWide: false));
    }

    [Fact]
    public void Draw_WhenTheSeedIsBelowNone_ShouldStartFromItsSize()
    {
        // Arrange
        var sut = new LehmerGenerator(-7);
        var ofSeven = new LehmerGenerator(7);

        // Act & Assert
        sut.Draw(isWide: false).ShouldBe(ofSeven.Draw(isWide: false));
    }
}
