using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// <c>Fortran.Transfer</c>, the storage of one value read as a value of
/// another type: between numbers of one size, to a wider one and to a
/// narrower one.
/// </summary>
public class FortranTransferTests
{
    [Theory]
    [InlineData(1.5, 4609434218613702656L)]
    [InlineData(-0.0, long.MinValue)]
    [InlineData(double.PositiveInfinity, 9218868437227405312L)]
    public void Transfer_WhenTheTypesAreOfOneSize_ShouldGiveTheSameBitsAndBack(double value, long expected)
    {
        // Act
        var bits = Fortran.Transfer<double, long>(value);
        var back = Fortran.Transfer<long, double>(bits);

        // Assert
        bits.ShouldBe(expected);
        BitConverter.DoubleToInt64Bits(back).ShouldBe(BitConverter.DoubleToInt64Bits(value));
    }

    [Fact]
    public void Transfer_WhenTheResultIsWider_ShouldLeaveNothingInTheBytesTheValueHasNot()
    {
        // Act: every bit of the narrower set.
        var wide = Fortran.Transfer<int, long>(-1);

        // Assert: the four bytes that come first in the machine's order,
        // and nothing in the rest.
        wide.ShouldBe(BitConverter.IsLittleEndian ? 0xFFFFFFFFL : unchecked((long)0xFFFFFFFF00000000UL));
    }

    [Fact]
    public void Transfer_WhenTheResultIsNarrower_ShouldGiveTheBytesThatComeFirst()
    {
        // Act
        var narrow = Fortran.Transfer<long, int>(0x0102030405060708L);

        // Assert
        narrow.ShouldBe(BitConverter.IsLittleEndian ? 0x05060708 : 0x01020304);
    }
}
