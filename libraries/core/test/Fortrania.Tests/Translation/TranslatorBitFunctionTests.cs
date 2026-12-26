using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// The functions of Fortran 90 over the bits of a whole number, of 32
/// bits and of 64: a bit tested, set and cleared, a run of bits taken out
/// and turned round, all of them and the lowest of them; and MVBITS, with
/// its arguments by place and by name, and from a variable to itself. The
/// expected lines are what the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorBitFunctionTests : IDisposable
{
    private const string Source =
        """
        subroutine bits ( log )
          implicit none
          character*(*) log
          integer :: i, j, n
          integer(kind=8) :: k, m
          open ( 26, file=log, status='new' )
          write ( 26, '(3i6,2l2)' ) ibset ( 0, 3 ), ibclr ( 15, 0 ), ibits ( 12, 2, 2 ), btest ( 8, 3 ), btest ( 8, 2 )
          i = -1
          write ( 26, '(3i12)' ) ibclr ( i, 31 ), ibits ( i, 4, 28 ), ibset ( 0, 31 )
          write ( 26, '(4i12)' ) ishftc ( 1, 31 ), ishftc ( 1, -1 ), ishftc ( 6, 1, 3 ), ishftc ( 6, -1, 3 )
          write ( 26, '(3i12)' ) ishftc ( 255, 4, 8 ), ishftc ( 256 + 9, 2, 4 ), ishftc ( i, 7 )
          k = 0
          k = ibset ( k, 40 )
          m = ibits ( k, 38, 4 )
          write ( 26, '(i16,i4,2l2)' ) k, m, btest ( k, 40 ), btest ( k, 39 )
          write ( 26, '(2i22)' ) ishftc ( k, 30 ), ishftc ( 5_8, -1, 4 )
          k = ibclr ( k, 40 )
          write ( 26, '(i4)' ) k
          i = 0
          j = 11
          call mvbits ( j, 0, 4, i, 8 )
          write ( 26, '(2i8)' ) i, j
          call mvbits ( j, 1, 3, j, 5 )
          write ( 26, '(i8)' ) j
          n = 4
          call mvbits ( from = 255, frompos = 0, len = n, to = i, topos = 28 )
          write ( 26, '(i14)' ) i
          do n = 0, 3
            if ( btest ( 10, n ) ) write ( 26, '(a,i2)' ) 'bit', n
          end do
          close ( 26 )
        end subroutine bits
        """;

    private static readonly string[] Expected =
    [
        "     8    14     3 T F",
        "  2147483647   268435455 -2147483648",
        " -2147483648 -2147483648           5           3",
        "         255         262          -1",
        "   1099511627776   4 T F",
        "                    64                    10",
        "   0",
        "    2816      11",
        "     171",
        "    -268432640",
        "bit 1",
        "bit 3",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenBitsAreTestedSetTakenTurnedAndMoved_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("bits.f90", Source, "BITS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("integer(kind=8) :: k|integer :: i|k = 1|i = 0|call mvbits ( k, 0, 4, i, 0 )", "MVBITS given")]
    [InlineData("real :: x|integer :: i|x = 1.0|i = ibset ( x, 2 )", "IBSET is given a real, which it cannot take.")]
    public void Translate_WhenABitFunctionIsGivenWhatItDoesNotTake_ShouldSaySo(string body, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\n" + body.Replace('|', '\n') + "\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
