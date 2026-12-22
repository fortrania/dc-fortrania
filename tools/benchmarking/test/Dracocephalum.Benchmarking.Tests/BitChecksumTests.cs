using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class BitChecksumTests
{
    [Fact]
    public void ToString_OfNothing_ShouldBeNoughts()
    {
        // Act & Assert
        default(BitChecksum).ToString().ShouldBe("0.0");
    }

    [Fact]
    public void Take_ShouldTakeTheUpperHalfOfTheBitsAndThenTheLower()
    {
        // Arrange: one is 3FF00000 above and nothing below, 1,072,693,248,
        // which is taken times 31 for the first checksum and times 127 for
        // the second, modulo two to the 31st less one.
        var sut = default(BitChecksum);

        // Act
        sut.Take(1.0);

        // Assert
        sut.ToString().ShouldBe($"{(1072693248L * 31) % 2147483647}.{(1072693248L * 127) % 2147483647}");
    }

    [Fact]
    public void Take_OfValuesInAnotherOrder_ShouldGiveAnotherChecksum()
    {
        // Arrange
        var forwards = default(BitChecksum);
        var backwards = default(BitChecksum);

        // Act
        forwards.Take(1.5);
        forwards.Take(-2.25);
        backwards.Take(-2.25);
        backwards.Take(1.5);

        // Assert
        forwards.ToString().ShouldNotBe(backwards.ToString());
    }

    [Fact]
    public void Take_OfNoughtsOfEitherSign_ShouldTellThemApart()
    {
        // Arrange
        var above = default(BitChecksum);
        var below = default(BitChecksum);

        // Act
        above.Take(0.0);
        below.Take(-0.0);

        // Assert: the bits are what is compared, not the values.
        above.ToString().ShouldNotBe(below.ToString());
    }
}
