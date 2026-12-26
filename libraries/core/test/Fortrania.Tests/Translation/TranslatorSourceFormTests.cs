using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Forms of source that no standard has, or that the language's own rule
/// forbids, and that compilers in wide use take: a character constant cut
/// in two with no ampersand where it goes on; a comma between the control
/// list and the list of what is written; and MAX, MIN and MOD of whole
/// numbers of two sizes or reals of two precisions. The expected lines
/// are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorSourceFormTests : IDisposable
{
    private const string Source =
        """
        subroutine srcf ( log )
          implicit none
          character*(*) log
          integer :: i, n
          integer(kind=8) :: k
          real :: r
          double precision :: d
          open ( 26, file=log, status='new' )
          write ( 26, &
            '(2x,i4, &
            2x,i4)' ) &
            1, 2
          write ( 26, '(a)' ) 'ab&
            cd'
          write ( 26, '(a)' ) 'left&
              &right'
          i = 7
          n = 3
          write ( 26, '(2i4)' ), i, n
          write ( 26, * ), 'star', i
          k = 10000000000_8
          r = 2.5
          d = 1.25d0
          write ( 26, '(f8.3,f8.3)' ) min ( d, 1.0 ), max ( r, d )
          write ( 26, '(i14,i4)' ) max ( k, i ), mod ( k, n )
          write ( 26, '(f8.3)' ) mod ( d, r ) + min ( r, 0.5d0, 3.0 )
          write ( 26, '(i4)' ) kind ( 1 ) + min ( i, 2_8 )
          close ( 26 )
        end subroutine srcf
        """;

    private static readonly string[] Expected =
    [
        "     1     2",
        "abcd",
        "leftright",
        "   7   3",
        " star           7",
        "   1.000   2.500",
        "   10000000000   1",
        "   1.750",
        "   6",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenSourceIsWrittenInFormsCompilersTakeBesideTheStandard_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("srcf.f90", Source, "SRCF");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("integer :: i|i = 1|write ( 6, '(i4)' ),", "A list is expected after the comma that follows the control list.")]
    [InlineData("integer :: i|real :: x|i = 1|x = 2.0|x = min ( x, i )", "The arguments of MIN differ in type: a real and an integer.")]
    [InlineData("double precision :: d|real :: x|x = 2.0|d = 1.0d0|d = sign ( d, x )", "The arguments of SIGN differ in type: a double precision value and a real.")]
    public void Translate_WhenSuchAFormGoesFurtherThanIsTaken_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
