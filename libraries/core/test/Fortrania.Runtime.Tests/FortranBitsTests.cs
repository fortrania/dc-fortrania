using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The runtime's functions over the bits of a whole number, at the edges
/// a translated program's comparison with the reference compiler does not
/// reach by itself: the highest bit, a run of every bit, and a turn by
/// nothing, by all the bits and by more than them.
/// </summary>
public unsafe class FortranBitsTests
{
    [Theory]
    [InlineData(8, 3, true)]
    [InlineData(8, 2, false)]
    [InlineData(int.MinValue, 31, true)]
    public void Btest_WhenAskedOfABit_ShouldSayWhetherItIsOne(int value, int place, bool expected) =>
        Fortran.Btest(value, place).ShouldBe(expected);

    [Fact]
    public void Btest_WhenTheNumberIsOf64Bits_ShouldReachItsHighestBit() =>
        Fortran.Btest(long.MinValue, 63).ShouldBeTrue();

    [Theory]
    [InlineData(0, 31, int.MinValue)]
    [InlineData(5, 1, 7)]
    public void Ibset_WhenGivenABit_ShouldSetItAndNoOther(int value, int place, int expected) =>
        Fortran.Ibset(value, place).ShouldBe(expected);

    [Theory]
    [InlineData(-1, 31, int.MaxValue)]
    [InlineData(7, 1, 5)]
    public void Ibclr_WhenGivenABit_ShouldClearItAndNoOther(int value, int place, int expected) =>
        Fortran.Ibclr(value, place).ShouldBe(expected);

    [Theory]
    [InlineData(12, 2, 2, 3)]
    [InlineData(-1, 0, 32, -1)]
    [InlineData(-1, 4, 28, 268435455)]
    [InlineData(-1, 5, 0, 0)]
    public void Ibits_WhenGivenARun_ShouldGiveItAsTheLowestBits(int value, int place, int length, int expected) =>
        Fortran.Ibits(value, place, length).ShouldBe(expected);

    [Fact]
    public void Ibits_WhenTheNumberIsOf64Bits_ShouldTakeARunAboveBit32()
    {
        // Act
        var run = Fortran.Ibits(1L << 40, 38, 4);

        // Assert
        run.ShouldBe(4L);
    }

    [Theory]
    [InlineData(6, 1, 3, 5)]
    [InlineData(6, -1, 3, 3)]
    [InlineData(6, 0, 3, 6)]
    [InlineData(6, 3, 3, 6)]
    [InlineData(265, 2, 4, 262)]
    [InlineData(1, 31, 32, int.MinValue)]
    public void Ishftc_WhenGivenHowManyBitsTurn_ShouldTurnThoseAndLeaveTheRest(int value, int count, int size, int expected) =>
        Fortran.Ishftc(value, count, size).ShouldBe(expected);

    [Fact]
    public void Ishftc_WhenTheNumberIsOf64Bits_ShouldTurnAllOfThem()
    {
        // Act
        var turned = Fortran.Ishftc(long.MinValue, 1);

        // Assert
        turned.ShouldBe(1L);
    }

    [Fact]
    public void MoveBits_WhenFromAndToAreOneVariable_ShouldReadTheRunBeforeItStores()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        var value = 11;
        var fromPlace = 1;
        var length = 3;
        var toPlace = 5;

        // Act
        Fortran.MoveBits(context, &value, &fromPlace, &length, &value, &toPlace);

        // Assert
        value.ShouldBe(171);
    }

    [Fact]
    public void MoveBits_WhenTheRunHasNoBits_ShouldStoreNothing()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        var from = -1;
        var to = 5;
        var place = 0;
        var length = 0;

        // Act
        Fortran.MoveBits(context, &from, &place, &length, &to, &place);

        // Assert
        to.ShouldBe(5);
    }
}
