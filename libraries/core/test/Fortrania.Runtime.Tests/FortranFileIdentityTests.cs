using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// What a provider knows a file by: which two are one file, by the name
/// where the system says nothing of the file and by what the system knows
/// it by where it does.
/// </summary>
public class FortranFileIdentityTests
{
    [Theory]
    [InlineData("table.bin", "table.bin", StringComparison.Ordinal, true)]
    [InlineData("table.bin", "TABLE.BIN", StringComparison.Ordinal, false)]
    [InlineData("table.bin", "TABLE.BIN", StringComparison.OrdinalIgnoreCase, true)]
    [InlineData("table.bin", "other.bin", StringComparison.OrdinalIgnoreCase, false)]
    public void Equals_WhenTwoAreKnownByName_ShouldCompareTheNamesAsTheProviderSaid(string one, string another, StringComparison comparison, bool expected)
    {
        // Arrange
        var sut = new FortranFileIdentity(one, comparison);
        var other = new FortranFileIdentity(another, comparison);

        // Act
        var actual = (sut.Equals(other), sut == other, sut != other, sut.Equals((object)other));
        var isHashedAlike = sut.GetHashCode() == other.GetHashCode();

        // Assert: equal ones hash alike, which a table of files relies on.
        actual.ShouldBe((expected, expected, !expected, expected));
        (!expected || isHashedAlike).ShouldBeTrue();
    }

    [Fact]
    public void Equals_WhenTheSystemKnowsBoth_ShouldCompareWhatItKnowsThemByAndNotTheirNames()
    {
        // Arrange: two names of one file, and one name that came to stand
        // for another file.
        var sut = new FortranFileIdentity("table.bin", volume: 7, fileId: 40);
        var link = new FortranFileIdentity("link-to-table.bin", volume: 7, fileId: 40);
        var replaced = new FortranFileIdentity("table.bin", volume: 7, fileId: 41);
        var elsewhere = new FortranFileIdentity("table.bin", volume: 8, fileId: 40);

        // Act
        var actual = (sut == link, sut.GetHashCode() == link.GetHashCode(), sut == replaced, sut == elsewhere);

        // Assert
        actual.ShouldBe((true, true, false, false));
        (sut.HasSystemId, link.Name).ShouldBe((true, "link-to-table.bin"));
    }

    [Fact]
    public void Equals_WhenTheSystemKnowsOnlyOne_ShouldNeverSayTheyAreOneFile()
    {
        // Arrange: the same name, and a number that is all zeros, which a
        // name alone must not be taken for.
        var sut = new FortranFileIdentity("table.bin");
        var known = new FortranFileIdentity("table.bin", volume: 0, fileId: 0);

        // Act
        var actual = (sut == known, known == sut, sut.HasSystemId);

        // Assert
        actual.ShouldBe((false, false, false));
    }

    [Fact]
    public void Name_WhenNoValueWasEverGiven_ShouldBeEmptyAndEqualToAnotherSuch()
    {
        // Arrange
        var sut = default(FortranFileIdentity);

        // Act
        var actual = (sut.Name, sut.ToString(), sut == default, sut == new FortranFileIdentity(string.Empty), sut.GetHashCode() == new FortranFileIdentity(string.Empty).GetHashCode());

        // Assert
        actual.ShouldBe((string.Empty, string.Empty, true, true, true));
    }

    [Fact]
    public void Constructor_WhenTheComparisonIsNotOfTheSpelling_ShouldRefuseIt()
    {
        // Arrange
        Action act = () => _ = new FortranFileIdentity("table.bin", StringComparison.CurrentCulture);

        // Act
        var exception = Should.Throw<ArgumentOutOfRangeException>(act);

        // Assert
        exception.ParamName.ShouldBe("comparison");
    }
}
