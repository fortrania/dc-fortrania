using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// A plan a context keeps: that it serves the products of its type and
/// sizes, and no other.
/// </summary>
public class PlannedMatrixProductTests
{
    [Theory]
    [InlineData(typeof(double), 3, 4, 5, true)]
    [InlineData(typeof(float), 3, 4, 5, false)]
    [InlineData(typeof(double), 2, 4, 5, false)]
    [InlineData(typeof(double), 3, 1, 5, false)]
    [InlineData(typeof(double), 3, 4, 6, false)]
    public void IsOf_WhenGivenATypeAndSizes_ShouldSayWhetherThePlanIsOfThem(Type elementType, long rows, long columns, long shared, bool expected)
    {
        // Arrange
        var sut = new PlannedMatrixProduct(typeof(double), 3, 4, 5, default);

        // Act
        var isOf = sut.IsOf(elementType, rows, columns, shared);

        // Assert
        isOf.ShouldBe(expected);
    }

    [Fact]
    public void IsOf_WhenNoPlanIsKept_ShouldSayNo()
    {
        // Arrange: sizes of nothing, as a place holds before its first plan.
        var sut = default(PlannedMatrixProduct);

        // Act
        var isOf = sut.IsOf(typeof(double), 0, 0, 0);

        // Assert
        isOf.ShouldBeFalse();
    }
}
