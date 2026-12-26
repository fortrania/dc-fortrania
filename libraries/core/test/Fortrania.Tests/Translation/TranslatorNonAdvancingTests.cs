using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A formatted WRITE that does not end its record, ADVANCE = 'NO': pieces
/// of one record ended by a statement that advances; one with no items; a
/// position counted from where the statement began; a slash and a format
/// that starts again inside such a statement; the word given by a
/// variable; a list-directed statement that goes on in the record; and a
/// record left open when the file is closed. The expected lines are what
/// the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorNonAdvancingTests : IDisposable
{
    private const string Source =
        """
        subroutine nadv ( log )
          implicit none
          character*(*) log
          integer i
          character ( len = 3 ) how
          open ( 26, file=log, status='new' )
          ! Pieces of one record, ended by a statement that advances.
          do i = 1, 4
            write ( 26, '(2x,i4)', advance = 'no' ) i * 11
          end do
          write ( 26, '(a)', advance = 'YES' ) ' end'
          ! Blanks the format ends with are the record's.
          write ( 26, '(i2,3x)', advance = 'no' ) 7
          write ( 26, '(a)' ) '|'
          ! One that does not advance and has no items; an empty one that ends it.
          write ( 26, '(a)', advance = 'no' ) 'label: '
          write ( 26, '(a)', advance = 'no' )
          write ( 26, '(f6.2)' ) 3.5
          write ( 26, '(a)', advance = 'no' ) 'bare'
          write ( 26, * )
          ! A position is counted from where the statement began.
          write ( 26, '(a)', advance = 'no' ) 'abc'
          write ( 26, '(t3,a)', advance = 'no' ) 'X'
          write ( 26, '(1x,a)' ) 'z'
          ! A slash ends a record inside such a statement, and the last stays open.
          write ( 26, '(a,/,a)', advance = 'no' ) 'first', 'second'
          write ( 26, '(a)' ) ' more'
          ! More items than the format has: the format starts again on a new record.
          write ( 26, '(i3)', advance = 'no' ) 1, 2, 3
          write ( 26, '(a)' ) '!'
          ! The word is given by a variable, in any case, with blanks after it.
          how = 'No '
          write ( 26, '(a)', advance = how ) 'one'
          how = 'yes'
          write ( 26, '(a)', advance = how ) 'two'
          ! A list-directed statement after one that does not advance.
          write ( 26, '(a)', advance = 'no' ) 'n ='
          write ( 26, * ) 7
          ! A word that is neither is the statement's failure, and writes nothing.
          how = 'may'
          write ( 26, '(a)', advance = how, iostat = i ) 'never'
          write ( 26, '(l2)' ) i /= 0
          ! A record left open when the file is closed is ended.
          write ( 26, '(a)', advance = 'no' ) 'last'
          close ( 26 )
        end subroutine nadv
        """;

    private static readonly string[] Expected =
    [
        "    11    22    33    44 end",
        " 7   |",
        "label:   3.50",
        "bare",
        "abc  X z",
        "first",
        "second more",
        "  1",
        "  2",
        "  3!",
        "onetwo",
        "n =           7",
        " T",
        "last",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenStatementsDoNotAdvance_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("nadv.f90", Source, "NADV");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("write ( 26, *, advance = 'no' ) 1")]
    [InlineData("write ( 26, '(i3)', rec = 2, advance = 'no' ) 1")]
    [InlineData("write ( t, '(i3)', advance = 'no' ) 1")]
    public void Translate_WhenAdvanceIsWhereTheLanguageDoesNotHaveIt_ShouldRefuseIt(string statement)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\ncharacter ( len = 9 ) t\n" + statement + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains("ADVANCE in a list-directed statement, with a record number, or on a character variable", StringComparison.Ordinal));
    }

    [Fact]
    public void Translate_WhenAReadDoesNotAdvance_ShouldRefuseIt()
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\ncharacter c\nread ( 5, '(a)', advance = 'no' ) c\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains("READ with ADVANCE", StringComparison.Ordinal));
    }
}
