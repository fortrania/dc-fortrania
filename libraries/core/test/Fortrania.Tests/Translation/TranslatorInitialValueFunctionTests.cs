using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A first value given where a variable is declared and worked out with
/// the language's functions, <c>CHARACTER :: TAB = ACHAR ( 9 )</c>: of
/// text, of numbers, in an array written out. The expected line is what
/// the reference compiler's program wrote.
/// </summary>
public sealed class TranslatorInitialValueFunctionTests : IDisposable
{
    private const string Source =
        """
        subroutine ival ( log )
          implicit none
          character*(*) log
          character :: tab = achar ( 65 )
          character ( len = 3 ) :: two(2) = (/ 'ab' // char ( 67 ), 'xyz' /)
          real, dimension ( 2 ) :: x = (/ 1.0, huge ( 1.0 ) /)
          integer :: n = max ( 2, 3 ) + bit_size ( 1 )
          real ( kind = 8 ) :: p = sqrt ( 16.0D+00 ) + epsilon ( 1.0D+00 )
          open ( 26, file=log, status='new' )
          write ( 26, '(a,1x,2a,i4,2g14.6,g24.16)' ) tab, two, n, x, p
          close ( 26 )
        end subroutine ival
        """;

    private static readonly string[] Expected =
    [
        "A abCxyz  35   1.00000      0.340282E+39   4.000000000000000    ",
    ];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenFirstValuesAreWorkedOutWithFunctions_ShouldWriteWhatTheReferenceCompilersProgramWrites()
    {
        // Act
        var lines = _translation.Run("ival.f90", Source, "IVAL");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenAFirstValueIsOfAFunctionNotWorkedOutWhenTranslating_ShouldRefuseIt()
    {
        // Act
        var result = _translation.Translate("try.f90", "subroutine s\nreal :: p = atan ( 1.0 )\np = p + 1.0\nend subroutine s\n");

        // Assert
        result.Messages.Where(message => message.IsError).ShouldContain(message => message.Text.Contains("a DATA value that is not a constant", StringComparison.Ordinal));
    }
}
