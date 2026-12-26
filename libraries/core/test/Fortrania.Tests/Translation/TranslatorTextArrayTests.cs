using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Text in the temporary arrays a statement over arrays takes: an array
/// of text written out, with an implied DO and without; a section stored
/// to from another section of itself, which wants a copy first; a single
/// value of text read from the array that is stored to; a section whose
/// elements lie apart, an array written out and an expression of arrays
/// given to a procedure; RESHAPE and TRANSPOSE of text; and a function
/// that gives text given an array worked out. The expected lines are
/// what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorTextArrayTests : IDisposable
{
    private const string Source =
        """
        subroutine tarr ( log )
          implicit none
          character*(*) log
          character(len=3) :: c(4), d(4), e(2,2), f(2,2), one
          character(len=5) :: w(4)
          character(len=2) :: p(3)
          integer :: k(2), n, i
          open ( 26, file=log, status='new' )
          c = (/ 'abc', 'def', 'ghi', 'jkl' /)
          write ( 26, '(4(a,1x))' ) c
          c(2:4) = c(1:3)
          write ( 26, '(4(a,1x))' ) c
          d = c(4:1:-1)
          write ( 26, '(4(a,1x))' ) d
          c(1:2) = c(2:1:-1)
          write ( 26, '(4(a,1x))' ) c
          call show ( c(1:4:2) )
          call show ( (/ 'xy ', 'zw ' /) )
          call show ( c(1:2) // d(3:4) )
          w = c // 'XY'
          write ( 26, '(4(a,1x))' ) w
          c = c(2)
          write ( 26, '(4(a,1x))' ) c
          c = (/ 'abc', 'def', 'ghi', 'jkl' /)
          c(2:4) = c(1)
          write ( 26, '(4(a,1x))' ) c
          c = (/ 'abc', 'def', 'ghi', 'jkl' /)
          c(2:3) = c(1)(2:3)
          write ( 26, '(4(a,1x))' ) c
          c(1:3) = c(2)(1:1) // c(3)(2:3)
          write ( 26, '(4(a,1x))' ) c
          e = reshape ( d, (/ 2, 2 /) )
          f = transpose ( e )
          write ( 26, '(4(a,1x))' ) e, f
          write ( 26, '(2a2)' ) (/ 'a', 'b' /)
          n = 2
          one = 'q'
          write ( 26, '(4(a,1x))' ) (/ one, c(n), 'zzz' /)
          p = (/ ( 'ab', i = 1, 3 ) /)
          write ( 26, '(3(a,1x))' ) p
          p = (/ ( c(i)(2:3), i = 3, 1, -1 ) /)
          write ( 26, '(3(a,1x))' ) p
          k = (/ 2, 1 /)
          d(1:2) = c(k)
          write ( 26, '(4(a,1x))' ) d
          write ( 26, '(a)' ) pick ( (/ 'first ', 'second' /) )
          if ( pick ( c(1:3:2) // 'xyz' ) /= 'abcxyz' ) write ( 26, '(a)' ) 'picked'
          close ( 26 )
        contains
          function pick ( names )
            character(len=*) :: names(2)
            character(len=8) :: pick
            pick = names(2)
          end function
        end subroutine tarr

        subroutine show ( names )
          implicit none
          character(len=*) :: names(2)
          write ( 26, '(i3,2(1x,a))' ) len ( names ), names
        end subroutine show
        """;

    private static readonly string[] Expected =
    [
        "abc def ghi jkl",
        "abc abc def ghi",
        "ghi def abc abc",
        "abc abc def ghi",
        "  3 abc def",
        "  3 xy  zw ",
        "  6 abcabc abcabc",
        "abcXY abcXY defXY ghiXY",
        "abc abc abc abc",
        "abc abc abc abc",
        "abc bc  bc  jkl",
        "bc  bc  bc  jkl",
        "ghi def abc abc",
        "ghi abc def abc",
        " a b",
        "q   bc  zzz",
        "ab ab ab",
        "c  c  c ",
        "bc  bc  abc abc",
        "second  ",
        "picked",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenStatementsOverArraysWorkTextOut_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("tarr.f90", Source, "TARR");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenATextSectionIsStoredToFromAnotherOfItself_ShouldCopyThroughMemoryAsLongAsItsElements()
    {
        // Act
        _translation.Translate("tarr.f90", Source).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: the length of an element is measured, and the memory
        // taken is so many elements of that length.
        var unit = File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "TARR.g.cs")).ReplaceLineEndings("\n");
        unit.ShouldMatch(@"(l_\d+) = 3;\s+var (t_\d+)_mark = _context\.DynamicLayoutArena\.GetMark\(\);\s+\2 = \(byte\*\)_context\.DynamicLayoutArena\.Take\(\(long\)3 \* \1\);");
    }

    [Theory]
    [InlineData("character(len=3) :: c(2)|c = (/ 'abc', 'de' /)", "The values of an array written out are text of 3 and of 2 characters, and the language has them all of one length.")]
    public void Translate_WhenTextInAStatementOverArraysIsWrongOrNotHandled_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
