using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A READ or WRITE, on a unit or on a character variable, whose list calls
/// a function that itself reads or
/// writes: into a character variable and back out of it, twice in one
/// list, as text, in a function that calls itself between its own
/// statements, and on another unit;
/// and the same in a statement that does not advance. The statement is a
/// value its method holds, so the one inside has its own. The expected
/// lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorStatementInsideStatementTests : IDisposable
{
    private const string Source =
        """
        subroutine nest ( log )
          implicit none
          character*(*) log
          integer i, twice, depth, other, listed, deep
          character ( len = 30 ) line
          character ( len = 6 ) label
          integer v(4)
          character ( len = 4 ) word
          open ( 26, file=log, status='new' )
          open ( 27, status='scratch' )
          ! A function of the list writes a number into text and reads it back.
          do i = 1, 3
            write ( 26, '(a,i4,a)' ) 'b', twice ( i ), 'c'
          end do
          ! Two of them in one list, and one that gives text.
          write ( 26, '(i3,1x,a,1x,i3)' ) twice ( 4 ), label ( 7 ), twice ( 5 )
          ! One that calls itself, each call with a statement of its own.
          write ( 26, '(a,i3,a)' ) '[', depth ( 3 ), ']'
          ! One that writes to another unit, by a format, in the middle.
          write ( 26, '(a,i3,a)' ) '<', other ( 9 ), '>'
          rewind ( 27 )
          read ( 27, '(i5)' ) i
          write ( 26, '(i5)' ) i
          ! The same in a statement that does not advance, and after it.
          write ( 26, '(a,i3)', advance = 'no' ) 'x', twice ( 6 )
          write ( 26, '(a,a)' ) ' ', label ( 8 )
          ! A list-directed WRITE with such functions in its list, and one that
          ! is itself list-directed inside it, on another unit.
          write ( 26, * ) 'list', twice ( 7 ), label ( 9 ), listed ( 3 )
          ! A READ whose list has a function that reads and writes: the subscript
          ! of what is read into is worked out in the middle of the statement.
          open ( 28, status='scratch' )
          write ( 28, '(3i4)' ) 10, 20, 30
          write ( 28, '(a)' ) 'next'
          rewind ( 28 )
          v = 0
          read ( 28, '(i4,i4,i4)' ) v(twice ( 1 )), v(twice ( 2 ) - 3), v(3)
          read ( 28, '(a)' ) word
          write ( 26, '(4i4,1x,a)' ) v, word
          close ( 28 )
          ! A list-directed READ with such a function in a subscript.
          open ( 29, status='scratch' )
          write ( 29, '(a)' ) ' 7, 8  2*9'
          rewind ( 29 )
          v = 0
          read ( 29, * ) v(twice ( 2 )), v(1), v(twice ( 1 )), v(3)
          write ( 26, '(4i4)' ) v
          close ( 29 )
          ! A statement on a character variable with such functions in its list:
          ! one that calls itself from the list of its own statement, a
          ! list-directed one, and reads of both kinds.
          write ( 26, '(a,i3,a)' ) '{', deep ( 3 ), '}'
          write ( line, * ) twice ( 11 ), label ( 3 )
          write ( 26, '(a)' ) line
          line = ' 5 6'
          read ( line, * ) v(twice ( 1 )), v(1)
          read ( line, '(i2,i2)' ) v(3), v(twice ( 2 ))
          write ( 26, '(4i4)' ) v
          ! Unformatted statements with such functions in their lists.
          open ( 30, status='scratch', form='unformatted' )
          write ( 30 ) twice ( 20 ), twice ( 21 )
          rewind ( 30 )
          v = 0
          read ( 30 ) v(twice ( 1 )), v(twice ( 2 ))
          write ( 26, '(4i4)' ) v
          close ( 30 )
          ! Formatted statements that name a record, with such functions.
          open ( 31, status='scratch', access='direct', form='formatted', recl=8 )
          write ( 31, '(2i4)', rec = twice ( 1 ) ) twice ( 30 ), twice ( 31 )
          write ( 31, '(2i4)', rec = 1 ) 1, 2
          v = 0
          read ( 31, '(2i4)', rec = 2 ) v(twice ( 1 )), v(twice ( 2 ))
          read ( 31, '(2i4)', rec = 1 ) v(1), v(3)
          write ( 26, '(4i4)' ) v
          close ( 31 )
          close ( 27 )
          close ( 26 )
        end subroutine nest
        function twice ( k )
          implicit none
          integer twice, k
          character ( len = 8 ) s
          write ( s, '(i8)' ) 2 * k
          read ( s, '(i8)' ) twice
        end function twice
        function label ( k )
          implicit none
          character ( len = 6 ) label
          integer k
          write ( label, '(a,i2.2,a)' ) 'no', k, '!'
        end function label
        recursive function depth ( k ) result ( r )
          implicit none
          integer k, r
          character ( len = 12 ) s
          if ( k == 0 ) then
            r = 0
          else
            r = depth ( k - 1 )
            write ( s, '(i4,i4)' ) k, r
            read ( s, '(4x,i4)' ) r
            r = r + k
          end if
        end function depth
        function other ( k )
          implicit none
          integer other, k
          write ( 27, '(i5)' ) k * 111
          other = k
        end function other
        function listed ( k )
          implicit none
          integer listed, k
          write ( 27, * ) 'inside', k
          listed = k + 1
        end function listed
        recursive function deep ( k ) result ( r )
          implicit none
          integer k, r
          character ( len = 12 ) s
          if ( k == 0 ) then
            r = 0
          else
            write ( s, '(i4,i4)' ) k, deep ( k - 1 )
            read ( s, '(4x,i4)' ) r
            r = r + k
          end if
        end function deep
        """;

    private static readonly string[] Expected =
    [
        "b   2c",
        "b   4c",
        "b   6c",
        "  8 no07!   10",
        "[  6]",
        "<  9>",
        "  999",
        "x 12 no08! ",
        " list          14 no09!            4",
        "  20  10  30   0 next",
        "   8   9   9   7",
        "{  6}",
        "          22 no03!            ",
        "   6   5   5   6",
        "   0  40   0  42",
        "   1  60   2  62",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenAFunctionOfAListReadsOrWrites_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("nest.f90", Source, "NEST");

        // Assert
        lines.ShouldBe(Expected);
    }
}
