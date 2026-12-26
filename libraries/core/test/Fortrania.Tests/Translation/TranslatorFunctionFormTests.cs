using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Small forms of the language's functions that programs of Fortran 90
/// lean on: a function that rounds given the kind of what it gives; CHAR
/// and ACHAR in a constant; the two parts of a complex value of different
/// types; BIT_SIZE; and two extensions in wide use, IMAG and COMPLEX. The
/// expected lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorFunctionFormTests : IDisposable
{
    private const string Source =
        """
        subroutine sfrm ( log )
          implicit none
          character*(*) log
          character, parameter :: tab = char ( 9 )
          character, parameter :: bang = achar ( 33 )
          character :: q = achar ( 63 )
          character(len=3), parameter :: abc = char ( 97 ) // achar ( 98 ) // 'c'
          real :: r
          double precision :: d
          complex :: c
          double complex :: z
          integer :: i
          integer(kind=8) :: k
          open ( 26, file=log, status='new' )
          r = 2.5
          d = -3.5d0
          write ( 26, '(4i6)' ) nint ( r, kind = 4 ), nint ( d, kind = 4 ), nint ( r, 4 ), floor ( d, kind = 4 )
          k = nint ( 3.0d10 + 0.6d0, kind = 8 )
          write ( 26, '(i14)' ) k
          write ( 26, '(i6)' ) ceiling ( r, kind = 4 )
          write ( 26, '(2f8.2)' ) aint ( 2.7, kind = 8 ), anint ( 2.5d0, kind = 4 )
          c = ( 1.5, -2.5 )
          z = ( 3.0d0, 4.5d0 )
          write ( 26, '(2f8.2)' ) imag ( c ), imag ( z )
          z = complex ( 1.0d0, 2 )
          c = complex ( 3.0, 4.0 )
          write ( 26, '(4f8.2)' ) z, c
          z = cmplx ( 5, 0.5d0, kind = 8 )
          write ( 26, '(2f8.2)' ) z
          i = 0
          write ( 26, '(2i4)' ) bit_size ( i ), bit_size ( k )
          k = bit_size ( k ) * 100000000_8 * 100
          write ( 26, '(i14)' ) k
          write ( 26, '(5a)' ) '[', bang, q, abc, ']'
          write ( 26, '(2i4)' ) ichar ( tab ), len ( abc )
          close ( 26 )
        end subroutine sfrm
        """;

    private static readonly string[] Expected =
    [
        "     3    -4     3    -4",
        "   30000000001",
        "     3",
        "    2.00    3.00",
        "   -2.50    4.50",
        "    1.00    2.00    3.00    4.00",
        "    5.00    0.50",
        "  32  64",
        "  640000000000",
        "[!?abc]",
        "   9   3",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenFunctionsAreWrittenInTheirSmallFormsOfFortran90_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("sfrm.f90", Source, "SFRM");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("integer(kind=8) :: k|k = floor ( 2.5d0, kind = 8 )", "FLOOR to a whole number of 64 bits is not handled yet.")]
    [InlineData("complex :: c|c = complex ( (1.0, 2.0), 3.0 )", "COMPLEX is given a complex value, which it cannot take.")]
    public void Translate_WhenASmallFormIsNotHandledOrIsWrong_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
