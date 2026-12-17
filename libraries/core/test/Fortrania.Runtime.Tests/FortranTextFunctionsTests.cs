using System.Text;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The functions of Fortran 90 over character values: those that give a part
/// of their argument as that part, those that move it into a place of the
/// caller's, the character of a code, and the searches.
/// </summary>
public unsafe class FortranTextFunctionsTests
{
    [Theory]
    [InlineData("  ab  ", 4)]
    [InlineData("ab", 2)]
    [InlineData("   ", 0)]
    [InlineData("", 0)]
    public void Trim_WhenGivenAValue_ShouldGiveItsOwnFirstPartWithoutTrailingBlanks(string value, int expected)
    {
        // Arrange
        var bytes = Encoding.ASCII.GetBytes(value + "#");
        int trimmed;

        fixed (byte* text = bytes)
        {
            // Act
            var start = Fortran.Trim(text, value.Length, &trimmed);

            // Assert
            ((nint)start).ShouldBe((nint)text);
            trimmed.ShouldBe(expected);
        }
    }

    [Theory]
    [InlineData("  ab  ", 2, 4)]
    [InlineData("ab", 0, 2)]
    [InlineData("   ", 3, 0)]
    [InlineData("", 0, 0)]
    public void SkipLeadingBlanks_WhenGivenAValue_ShouldGiveItsOwnLastPartFromItsFirstCharacterThatIsNoBlank(string value, int skipped, int expected)
    {
        // Arrange
        var bytes = Encoding.ASCII.GetBytes(value + "#");
        int remaining;

        fixed (byte* text = bytes)
        {
            // Act
            var start = Fortran.SkipLeadingBlanks(text, value.Length, &remaining);

            // Assert
            ((nint)start).ShouldBe((nint)(text + skipped));
            remaining.ShouldBe(expected);
        }
    }

    [Theory]
    [InlineData("  ab ", "ab   ", "   ab")]
    [InlineData("ab", "ab", "ab")]
    [InlineData("   ", "   ", "   ")]
    [InlineData(" a b  ", "a b   ", "   a b")]
    public void AdjustLeftAndRight_WhenGivenAValue_ShouldMoveItsBlanksToTheOtherEnd(string value, string left, string right)
    {
        // Arrange
        var source = Encoding.ASCII.GetBytes(value);
        var target = new byte[value.Length];

        fixed (byte* text = source, place = target)
        {
            // Act
            var leftward = Encoding.ASCII.GetString(Fortran.AdjustLeft(place, text, value.Length), value.Length);
            var rightward = Encoding.ASCII.GetString(Fortran.AdjustRight(place, text, value.Length), value.Length);

            // Assert
            leftward.ShouldBe(left);
            rightward.ShouldBe(right);
        }
    }

    [Fact]
    public void ToCharacter_WhenGivenEveryCode_ShouldGiveItsByteAndTheLowestByteOfALargerOne()
    {
        // Act & Assert
        for (var code = 0; code < 256; code++)
        {
            (*Fortran.ToCharacter(code)).ShouldBe((byte)code);
        }

        (*Fortran.ToCharacter(256 + 65)).ShouldBe((byte)'A');
    }

    [Theory]
    [InlineData("banana", "an", false, 2)]
    [InlineData("banana", "an", true, 4)]
    [InlineData("banana", "x", true, 0)]
    [InlineData("abc", "", false, 1)]
    [InlineData("abc", "", true, 4)]
    public void Index_WhenAskedFromTheFrontOrTheBack_ShouldFindWhereTheValueOccurs(string text, string sought, bool back, int expected) =>
        Search(text, sought, (t, tl, s, sl) => Fortran.Index(t, tl, s, sl, back)).ShouldBe(expected);

    [Theory]
    [InlineData("fortran", "tr", false, 3)]
    [InlineData("fortran", "tr", true, 5)]
    [InlineData("abc", "xyz", false, 0)]
    [InlineData("abc", "", false, 0)]
    public void Scan_WhenGivenASet_ShouldFindACharacterThatIsOneOfIt(string text, string set, bool back, int expected) =>
        Search(text, set, (t, tl, s, sl) => Fortran.Scan(t, tl, s, sl, back)).ShouldBe(expected);

    [Theory]
    [InlineData("aabc", "a", false, 3)]
    [InlineData("abcc", "c", true, 2)]
    [InlineData("aaa", "a", false, 0)]
    [InlineData("abc", "", false, 1)]
    public void Verify_WhenGivenASet_ShouldFindACharacterThatIsNoneOfIt(string text, string set, bool back, int expected) =>
        Search(text, set, (t, tl, s, sl) => Fortran.Verify(t, tl, s, sl, back)).ShouldBe(expected);

    private static int Search(string text, string other, SearchFunction search)
    {
        var searched = Encoding.ASCII.GetBytes(text + "#");
        var given = Encoding.ASCII.GetBytes(other + "#");
        fixed (byte* t = searched, s = given)
        {
            return search(t, text.Length, s, other.Length);
        }
    }

    private delegate int SearchFunction(byte* text, int textLength, byte* other, int otherLength);
}
