using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Subroutines of the language called with their arguments given by name,
/// some left out: <c>DATE_AND_TIME</c>, <c>SYSTEM_CLOCK</c> and
/// <c>CPU_TIME</c>; and <c>SYSTEM_CLOCK</c> itself, of a default integer.
/// What they give changes from run to run, so what is written is what
/// holds of it, as the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorIntrinsicArgumentNameTests : IDisposable
{
    private const string Source =
        """
        subroutine named ( log )
           character*(*) log
           integer values(8), count, rate, most, before, after
           character*8 date
           character*5 zone
           double precision t
           open ( 29, file=log, status='new' )
           call date_and_time ( values = values )
           write ( 29, '(a,l2)' ) 'year ', values(1) > 2000
           call date_and_time ( date = date, zone = zone )
           write ( 29, '(a,l2)' ) 'date ', date(1:2) == '20'
           call system_clock ( count_rate = rate, count_max = most )
           write ( 29, '(a,2i12)' ) 'clock', rate, most
           call system_clock ( before )
           call system_clock ( count = after )
           write ( 29, '(a,l2)' ) 'ahead', after >= before
           call cpu_time ( time = t )
           write ( 29, '(a,l2)' ) 'cpu  ', t >= 0
           close ( 29 )
        end subroutine named
        """;

    private static readonly string[] Expected =
    [
        "year  T",
        "date  T",
        "clock        1000  2147483647",
        "ahead T",
        "cpu   T",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenSubroutinesOfTheLanguageAreGivenTheirArgumentsByName_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("named.f90", Source, "NAMED");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Theory]
    [InlineData("subroutine s|integer v(8)|call date_and_time ( value = v )|end subroutine s", "DATE_AND_TIME has no argument VALUE")]
    [InlineData("subroutine s|integer v(8)|call date_and_time ( values = v, values = v )|end subroutine s", "DATE_AND_TIME given an argument twice")]
    [InlineData("subroutine s|real r|integer c|call system_clock ( c, count_rate = r )|end subroutine s", "SYSTEM_CLOCK given Real for its argument 2, which it takes of Integer alone for now")]
    public void Translate_WhenAnArgumentIsGivenByAName_TheSubroutineDoesNotHave_ShouldSayWhich(string source, string expected)
    {
        // Act
        var result = _translation.Translate("try.f90", source.Replace('|', '\n') + "\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains(expected, StringComparison.Ordinal));
    }
}
