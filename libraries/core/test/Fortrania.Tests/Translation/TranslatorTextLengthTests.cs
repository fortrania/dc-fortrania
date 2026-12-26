using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Text whose length is worked out as the call begins, CHARACTER ( LEN =
/// LEN ( S ) ) T: one value and an array of them, a length that comes to
/// nothing or below, and a length that stays as it was when what it was
/// worked out from changes. The text is assigned, joined, compared, cut,
/// written and passed on. The expected lines are what the reference
/// compiler's program wrote.
/// </summary>
public sealed class TranslatorTextLengthTests : IDisposable
{
    private const string Source =
        """
        subroutine alen ( log )
          implicit none
          character*(*) log
          integer k
          open ( 26, file=log, status='new' )
          call flip ( 'abcdef' )
          call flip ( 'xy' )
          k = 3
          call pad ( 'ab', k )
          k = 0
          call pad ( 'ab', k )
          call rows ( 'one', 2 )
          close ( 26 )
        end subroutine alen
        subroutine flip ( s )
          implicit none
          character ( len = * ) s
          character ( len = len ( s ) ) t
          integer i, n
          n = len ( s )
          do i = 1, n
            t(i:i) = s(n+1-i:n+1-i)
          end do
          write ( 26, '(a,i3,1x,a)' ) t, len ( t ), t(1:2) // '|'
          call show ( t )
        end subroutine flip
        subroutine pad ( s, n )
          implicit none
          character ( len = * ) s
          integer n, m
          character ( len = len ( s ) + 2 * n ) t
          character ( len = n - 5 ) none
          m = n
          n = 99
          t = s
          write ( 26, '(3a,2i4)' ) '[', t, ']', len ( t ), len ( none )
          t = '*' // s
          write ( 26, '(3a,i4)' ) '[', t // none, ']', index ( t, 'b' )
          n = m
        end subroutine pad
        subroutine rows ( s, n )
          implicit none
          character ( len = * ) s
          integer n, i
          character ( len = len ( s ) + 1 ) r(n), q(2)
          r = s
          q(1) = 'first'
          q(2) = r(2) // 'x'
          r(n)(1:1) = 'O'
          do i = 1, n
            write ( 26, '(4a)' ) r(i), '|', q(i), '|'
          end do
          if ( r(1) > r(2) ) write ( 26, '(a,i3)' ) 'more', len_trim ( r(1) )
        end subroutine rows
        subroutine show ( s )
          implicit none
          character ( len = * ) s
          write ( 26, '(a,i3)' ) s, len ( s )
        end subroutine show
        """;

    private static readonly string[] Expected =
    [
        "fedcba  6 fe|",
        "fedcba  6",
        "yx  2 yx|",
        "yx  2",
        "[ab      ]   8   0",
        "[*ab     ]   3",
        "[ab]   2   0",
        "[*a]   0",
        "one |firs|",
        "One |one |",
        "more  3",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenALengthIsSetAsTheCallBegins_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("alen.f90", Source, "ALEN");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("save t")]
    [InlineData("common / c / t")]
    public void Translate_WhenSuchTextIsKeptOrShared_ShouldRefuseIt(string placing)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s ( n )\ninteger n\ncharacter ( len = n ) t\n" + placing + "\nt = 'a'\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains("a CHARACTER length that is not constant", StringComparison.Ordinal));
    }
}
