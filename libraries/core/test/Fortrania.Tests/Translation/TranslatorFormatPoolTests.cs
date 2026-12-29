using Fortrania.Translation;
using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Formats written in the source, read once for their library: a format
/// of a <c>FORMAT</c> statement and one written in a statement, in two
/// units, each a field of the library's class that the statements of
/// both units take; and a format put together as the program runs, which
/// stays text. The expected lines are what the reference compiler's
/// program wrote.
/// </summary>
public sealed class TranslatorFormatPoolTests : IDisposable
{
    private const string Show =
        """
        subroutine show ( log )
           character*(*) log
           character*7 f
           open ( unit = 11, file = log, status = 'replace' )
           write ( 11, 100 ) 7
           write ( 11, '(1X,I3)' ) 8
           f = '(1X,I3)'
           write ( 11, f ) 9
           call more ( 11 )
           close ( 11 )
        100 format (1X,I3)
        end subroutine show
        """;

    private const string More =
        """
        subroutine more ( unit )
           integer unit, n
           character*4 text
           write ( unit, '(1X,I3)' ) 10
           text = ' 42 '
           read ( text, '(I4)' ) n
           write ( unit, '(1X,I3)' ) n
        end subroutine more
        """;

    private const string Parsed = "FortranFormatSpecification.Parse";

    private static readonly string[] Expected = ["   7", "   8", "   9", "  10", "  42"];

    private readonly LoggedTranslation _translation = new();

    public void Dispose() => _translation.Dispose();

    [Fact]
    public void Run_WhenFormatsAreReadOnce_ShouldWriteWhatTheReferenceCompilerDoes()
    {
        // Arrange
        _translation.Add("more.f90", More);

        // Act
        var lines = _translation.Run("show.f90", Show, "SHOW");

        // Assert
        lines.ShouldBe(Expected);
    }

    [Fact]
    public void Translate_WhenTwoUnitsHaveTheSameFormat_ShouldGiveBothTheOneFieldOfTheirLibrary()
    {
        // Arrange
        _translation.Add("more.f90", More);

        // Act
        _translation.Translate("show.f90", Show).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert: the units are written in the order of their names, so
        // the first format of MORE has the first field.
        var show = Read("SHOW.g.cs");
        var more = Read("MORE.g.cs");
        more.ShouldContain($"_io.BeginFormattedWrite(ProgramUnits.MORE.Value, unit_value, _format1 ??= {Parsed}(\"(1X,I3)\"u8));");
        more.ShouldContain($"_format2 ??= {Parsed}(\"(I4)\"u8));");
        show.ShouldContain($"_io.BeginFormattedWrite(ProgramUnits.SHOW.Value, 11, _format1 ??= {Parsed}(\"(1X,I3)\"u8));");
        show.ShouldNotContain("_format3");
        Read("Core.Formats.g.cs").ShouldContain(
            """
                private static FortranFormatSpecification? _format1; // (1X,I3)
                private static FortranFormatSpecification? _format2; // (I4)
            }
            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Translate_WhenAFormatIsPutTogetherAsTheProgramRuns_ShouldLeaveItAsText()
    {
        // Act
        _translation.Translate("show.f90", Show.Replace("call more ( 11 )", string.Empty, StringComparison.Ordinal)).Messages.Where(message => message.IsError).ShouldBeEmpty();

        // Assert
        Read("SHOW.g.cs").ShouldContain("_io.BeginFormattedWrite(ProgramUnits.SHOW.Value, 11, new ReadOnlySpan<byte>(f, 7));");
    }

    [Fact]
    public void Run_WhenFormatPoolingIsDisabled_ShouldWriteTheSameAndGiveEachStatementItsFormatAsText()
    {
        // Arrange
        _translation.Emit.FormatPooling = TranslationOptions.FormatPooling.Disabled;
        _translation.Add("more.f90", More);

        // Act
        var lines = _translation.Run("show.f90", Show, "SHOW");

        // Assert
        lines.ShouldBe(Expected);
        Read("SHOW.g.cs").ShouldContain("_io.BeginFormattedWrite(ProgramUnits.SHOW.Value, 11, \"(1X,I3)\"u8);");
        File.Exists(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", "Core.Formats.g.cs")).ShouldBeFalse();
    }

    private string Read(string file) =>
        File.ReadAllText(Path.Combine(_translation.Output, "Example.Toolkit", "Generated", "Core", file)).ReplaceLineEndings("\n");
}
