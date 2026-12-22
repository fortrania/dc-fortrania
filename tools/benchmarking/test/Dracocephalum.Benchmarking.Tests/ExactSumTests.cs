using Dracocephalum.Benchmarking.Shims.MatmulReferee;
using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class ExactSumTests
{
    private const double TwoTo53 = 9007199254740992;

    [Fact]
    public void ToDouble_OfASumThatCancels_ShouldKeepWhatEveryOrderOfAddingLoses()
    {
        // Arrange: a large product, one, and the large product taken off again.
        var sut = default(ExactSum);

        // Act
        sut.AddProduct(1e16, 1e16);
        sut.AddProduct(1, 1);
        sut.AddProduct(-1e16, 1e16);

        // Assert
        sut.ToDouble().ShouldBe(1);
    }

    [Theory]
    [InlineData(1, TwoTo53)]
    [InlineData(3, TwoTo53 + 4)]
    [InlineData(2, TwoTo53 + 2)]
    [InlineData(-1, -TwoTo53)]
    [InlineData(-3, -(TwoTo53 + 4))]
    public void ToDouble_OfAValueBetweenTwoDoubles_ShouldRoundToTheNearestAndATieToTheEvenOne(double added, double expected)
    {
        // Arrange: two to the 53rd, where doubles are two apart, and a little more.
        var sut = default(ExactSum);

        // Act
        sut.AddProduct(Math.Sign(added) * TwoTo53, 1);
        sut.AddProduct(added, 1);

        // Assert
        sut.ToDouble().ShouldBe(expected);
    }

    [Fact]
    public void ToDouble_OfAProductTooFineForADouble_ShouldRoundItOnce()
    {
        // Arrange: one and the next double, squared, is one, two steps and a little more.
        var next = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(1.0) + 1);
        var sut = default(ExactSum);

        // Act
        sut.AddProduct(next, next);

        // Assert
        sut.ToDouble().ShouldBe(BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(1.0) + 2));
    }

    [Fact]
    public void ToDouble_OfNothingAndOfNoughts_ShouldBeNought()
    {
        // Arrange
        var sut = default(ExactSum);

        // Act
        sut.AddProduct(0.0, 5.0);
        sut.AddProduct(-0.0, 5.0);

        // Assert
        default(ExactSum).ToDouble().ShouldBe(0);
        sut.ToDouble().ShouldBe(0);
    }

    [Fact]
    public void ToDouble_PastTheLargestAndBelowTheSmallest_ShouldBeAnInfinityAndTheSmallestOrNought()
    {
        // Arrange
        var large = default(ExactSum);
        var small = default(ExactSum);
        var smaller = default(ExactSum);

        // Act: half the smallest double is a tie, which goes to nought; three quarters of it goes up.
        large.AddProduct(-1e200, 1e200);
        small.AddProduct(double.Epsilon, 0.75);
        smaller.AddProduct(double.Epsilon, 0.5);

        // Assert
        large.ToDouble().ShouldBe(double.NegativeInfinity);
        small.ToDouble().ShouldBe(double.Epsilon);
        smaller.ToDouble().ShouldBe(0);
    }

    [Fact]
    public void ToSingle_ShouldRoundToASingleOnceAndNotThroughADouble()
    {
        // Arrange: two to the 24th and one, a tie between two singles,
        // and a little more that a double would have lost on the way:
        // rounded to a double first it is the tie again, and goes down.
        var sut = default(ExactSum);

        // Act
        sut.AddProduct(16777216, 1);
        sut.AddProduct(1, 1);
        sut.AddProduct(Math.ScaleB(1, -60), 1);

        // Assert
        sut.ToSingle().ShouldBe(16777218);
        ((float)(16777216.0 + 1 + Math.ScaleB(1, -60))).ShouldBe(16777216f);
    }

    [Fact]
    public void ToSingle_PastTheLargestSingle_ShouldBeAnInfinity()
    {
        // Arrange
        var sut = default(ExactSum);

        // Act
        sut.AddProduct(1e30, 1e30);

        // Assert
        sut.ToSingle().ShouldBe(double.PositiveInfinity);
        sut.ToDouble().ShouldBe(1e30 * 1e30);
    }

    [Fact]
    public void Multiply_OfOneProduct_ShouldBeTheProductTheProcessorRounds()
    {
        // Arrange: a sum of one product is that product rounded once,
        // which is what a processor gives of two doubles.
        var generator = new LehmerGenerator(77);
        var left = generator.Draw(isWide: true);
        var right = generator.Draw(isWide: true);

        // Act
        var product = RefereeShim.Multiply(new ShimCase("double", "wide", "lehmer", 77, 0, [1, 1, 1]));

        // Assert
        product.ShouldBe([left * right]);
    }

    [Fact]
    public void Multiply_OfSections_ShouldBeTheProductOfTheValuesHoweverTheyLie()
    {
        // Act
        var whole = RefereeShim.Multiply(new ShimCase("double", "wide", "lehmer", 9, 0, [3, 2, 4]));
        var sections = RefereeShim.Multiply(new ShimCase("double", "wide", "lehmer", 9, 0, [3, 2, 4, -2, 3, 5]));

        // Assert
        sections.ShouldBe(whole);
    }

    [Fact]
    public void Multiply_OfSingles_ShouldRoundTheDataFirstAndGiveSingles()
    {
        // Arrange
        var generator = new LehmerGenerator(77);
        var left = (float)generator.Draw(isWide: true);
        var right = (float)generator.Draw(isWide: true);

        // Act
        var product = RefereeShim.Multiply(new ShimCase("single", "wide", "lehmer", 77, 0, [1, 1, 1]));

        // Assert: a product of two singles is exact in a double.
        product.ShouldBe([(double)(float)((double)left * right)]);
    }
}
