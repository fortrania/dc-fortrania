using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// The functions of Fortran 90 over text: <c>TRIM</c>, and <c>ADJUSTL</c>
/// where the blanks it ends in do not count, given as a part of their
/// argument and copying nothing; <c>ADJUSTL</c> elsewhere and
/// <c>ADJUSTR</c>, moved into a place of the method's; the character of a
/// code and the code of a character in ASCII; and the searches, from the
/// back too. The expected lines are what the reference compiler's program
/// wrote.
/// </summary>
public sealed class TranslatorTextFunctionTests : IDisposable
{
    private const string Source =
        """
        subroutine texts ( log )
           character*(*) log
           character ( len = 12 ) :: s, u
           character ( len = 70 ) :: long
           character ( len = 3 ) :: e
           s = '   left'
           open ( 26, file=log, status='new' )
           write ( 26, '(a,a,a)' ) '[', trim ( s ), ']'
           write ( 26, '(a,a,a)' ) '[', adjustl ( s ), ']'
           write ( 26, '(a,a,a)' ) '[', adjustr ( s ), ']'
           write ( 26, '(a,a,a)' ) '[', trim ( adjustl ( s ) ), ']'
           write ( 26, '(2i4)' ) len_trim ( adjustl ( s ) ), len ( trim ( s ) )
           write ( 26, '(3i4)' ) len ( trim ( s ) // adjustl ( s ) ), len ( adjustr ( trim ( s ) ) ), len ( ( trim ( s ) ) )
           u = s
           u = adjustl ( u )
           write ( 26, '(a,a,a)' ) '[', u, ']'
           long = '          ' // 'a long value of more than sixty-four characters, moved left'
           long = adjustl ( long )
           write ( 26, '(a,a,a)' ) '[', trim ( long ), ']'
           if ( adjustl ( s ) == 'left' ) write ( 26, '(a)' ) 'equal'
           if ( lge ( adjustl ( s ), 'left' ) ) write ( 26, '(a)' ) 'not before'
           write ( 26, '(a,a,a,i3)' ) '[', trim ( s ) // '|' // trim ( '  ' ), ']', len ( trim ( s ) // '|' )
           e = '   '
           write ( 26, '(a,a,a,i3)' ) '[', trim ( e ), ']', len ( trim ( e ) )
           write ( 26, '(3a)' ) achar ( 72 ), char ( 105 ), achar ( 33 )
           write ( 26, '(2i4)' ) iachar ( 'A' ), ichar ( 'z' )
           write ( 26, '(4i4)' ) index ( 'banana', 'an' ), index ( 'banana', 'an', .true. ), index ( 'abc', '' ), index ( 'abc', '', .true. )
           write ( 26, '(4i4)' ) scan ( 'fortran', 'tr' ), scan ( 'fortran', 'tr', .true. ), scan ( 'abc', 'xyz' ), verify ( 'aabc', 'a' )
           write ( 26, '(2i4)' ) verify ( 'abcc', 'c', .true. ), verify ( 'aaa', 'a' )
           call shown ( trim ( adjustr ( s ) ), 26 )
           close ( 26 )
        end subroutine texts

        subroutine shown ( x, unit )
           character ( len = * ) x
           integer unit
           write ( unit, '(a,a,a,i3)' ) '<', x, '>', len ( x )
        end subroutine shown

        """;

    private static readonly string[] Expected =
    [
        "[   left]",
        "[left        ]",
        "[        left]",
        "[left]",
        "   4   7",
        "  19   7   7",
        "[left        ]",
        "[a long value of more than sixty-four characters, moved left]",
        "equal",
        "not before",
        "[   left|]  8",
        "[]  0",
        "Hi!",
        "  65 122",
        "   2   4   1   4",
        "   3   5   0   3",
        "   2   0",
        "<        left> 12",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenTheTextFunctionsOfFortran90AreCalled_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("texts.f90", Source, "TEXTS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenTrimAndAdjustlAreWhereTheirTrailingBlanksDoNotCount_ShouldCopyNothing()
    {
        // Act
        _translation.Translate("texts.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "TEXTS.g.cs"));
        unit.ShouldContain("Assign(u, 12, SkipLeadingBlanks(u, 12, &__i1), __i1);");
        unit.ShouldContain("Trim(SkipLeadingBlanks(s, 12, &__i1), __i1, &__i2), __i2)");
        unit.ShouldContain("IsEqual(SkipLeadingBlanks(s, 12, &__i1), __i1, ");
        unit.ShouldContain("AdjustRight(__s1, s, 12)");
        unit.ShouldContain("ToCharacter(72)");
    }

    [Fact]
    public void Translate_WhenAdjustlOfAValueOfAssumedLengthIsWritten_ShouldSaySoByName()
    {
        // Act
        var result = _translation.Translate(
            "try.f90",
            "subroutine s ( x )\ncharacter*(*) x\nwrite ( *, '(a)' ) adjustl ( x )\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(
            "ADJUSTL of a value of assumed length, outside an assignment, a comparison or TRIM", StringComparison.Ordinal));
    }
}
