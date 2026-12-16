using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// <c>RANDOM_NUMBER</c> and <c>RANDOM_SEED</c>: for a seed put, the numbers
/// the reference compiler's program gave, into a single value, a whole
/// array and a section, one element at a time in the order they lie; the
/// seed got back; and a program that refuses them as that compiler does.
/// </summary>
public sealed class TranslatorRandomNumberTests : IDisposable
{
    private const string Source =
        """
        subroutine draws ( log )
           character*(*) log
           integer n, i, seed(8), back(8)
           real x(5), m(2,3), s
           double precision d(3)
           open ( 29, file=log, status='new' )
           call random_seed ( size = n )
           write ( 29, '(a,i3)' ) 'size', n
           do i = 1, 8
              seed(i) = i * 12345 - 7
           end do
           call random_seed ( put = seed )
           call random_number ( x )
           write ( 29, '(5i9)' ) ( nint ( x(i) * 16777216.0 ), i = 1, 5 )
           call random_number ( harvest = d )
           write ( 29, '(3f18.0)' ) ( d(i) * 2d0**53, i = 1, 3 )
           call random_seed ( get = back )
           write ( 29, '(4i12)' ) back
           m = 0
           call random_number ( m(1:2,2:3) )
           write ( 29, '(6i9)' ) nint ( m * 16777216.0 )
           call random_seed ( put = back )
           if ( n == 8 ) call random_number ( harvest = m(:,2:3) )
           write ( 29, '(6i9)' ) nint ( m * 16777216.0 )
           call random_number ( s )
           write ( 29, '(i9)' ) nint ( s * 16777216.0 )
           call random_seed ( )
           call random_number ( s )
           write ( 29, '(l2)' ) s >= 0 .and. s < 1
           close ( 29 )
        end subroutine draws
        """;

    private static readonly string[] Expected =
    [
        "size  8",
        "  8174405   217206 12813587  5232194  1103891",
        "  796461261673281.  955906221769999.  604655448906095.",
        " -1145883792 -1428055775  1404260770   378875709",
        "  1456134158 -1239831424  2060454445  1396978643",
        "        0        0    86968 11959170  5264857 15157948",
        "        0        0    86968 11959170  5264857 15157948",
        " 10113000",
        " T",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenASeedIsPut_ShouldWriteTheNumbersTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("draws.f90", Source, "DRAWS");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("subroutine s|integer n, v(8)|call random_seed ( size = n, put = v )|end subroutine s", "RANDOM_SEED is given more than one of SIZE, PUT and GET")]
    [InlineData("subroutine s|integer v(4)|call random_seed ( put = v )|end subroutine s", "RANDOM_SEED is given V for PUT, of 4 elements, and a seed has 8.")]
    [InlineData("subroutine s|integer v|call random_seed ( get = v )|end subroutine s", "RANDOM_SEED is given a single value for GET, and takes an array.")]
    [InlineData("subroutine s ( v )|integer v(*)|call random_seed ( get = v )|end subroutine s", "whose size is assumed")]
    [InlineData("subroutine s|integer i|call random_number ( i )|end subroutine s", "RANDOM_NUMBER is given Integer, and takes a real.")]
    public void Translate_WhenTheProgramGivesThemWhatTheyCannotTake_ShouldSayWhat(string source, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", source.Replace('|', '\n') + "\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
