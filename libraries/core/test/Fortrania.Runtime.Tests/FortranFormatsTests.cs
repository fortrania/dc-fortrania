using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The format a formatted statement of a translation gives by
/// <see cref="Fortran.SpecOf"/>: read from its text where the field kept
/// for it holds nothing, and the field's own from then on.
/// </summary>
public class FortranFormatsTests
{
    [Fact]
    public void SpecOf_WhenTheFieldHoldsNothing_ShouldFillItWithTheFormatRead()
    {
        // Arrange
        FortranFormatSpecification? kept = null;

        // Act
        var sut = Fortran.SpecOf("(1X,I3)"u8, ref kept);

        // Assert
        sut.ShouldNotBeNull();
        kept.ShouldBeSameAs(sut);
    }

    [Fact]
    public void SpecOf_WhenTheFieldHoldsAFormat_ShouldGiveItAndReadNothing()
    {
        // Arrange
        var first = FortranFormatSpecification.Parse("(1X,I3)"u8);
        var kept = first;

        // Act
        var sut = Fortran.SpecOf("(1X,I3)"u8, ref kept);

        // Assert
        sut.ShouldBeSameAs(first);
        kept.ShouldBeSameAs(first);
    }
}
