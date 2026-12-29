using Shouldly;

namespace Fortrania.Tests.Emit;

/// <summary>
/// Runs the translated sample of list-directed text, and sets what it
/// wrote against what the reference compiler's program wrote.
/// </summary>
public class CSharpEmitterListDirectedTests
{
    private const string Driver =
        """
            private static string NewName() =>
                System.IO.Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N") + ".txt");

            private static string TakeText(string path)
            {
                var text = System.IO.File.ReadAllText(path);
                System.IO.File.Delete(path);
                return text;
            }

            public static string Output()
            {
                var path = NewName();
                var name = System.Text.Encoding.UTF8.GetBytes(path);
                using (var library = new Standalone())
                {
                    fixed (byte* file = name)
                    {
                        library.LDOUT(file, name.Length);
                    }
                }

                return TakeText(path);
            }

            public static string Report()
            {
                var path = NewName();
                var name = System.Text.Encoding.UTF8.GetBytes(NewName());
                var log = System.Text.Encoding.UTF8.GetBytes(path);
                using (var library = new Standalone())
                {
                    fixed (byte* file = name, report = log)
                    {
                        library.LDIN(file, name.Length, report, log.Length);
                    }
                }

                return TakeText(path);
            }
        """;

    private static readonly Lazy<TranslatedProgram> Program = new(() => TranslatedProgram.Compile(ListDirectedSample.Source, Driver));

    [Fact]
    public void Run_WhenValuesAreWrittenListDirected_ShouldLayEveryLineOutAsTheReferenceCompilerDoes() =>
        Lines(Program.Value.Run<string>("Output")).ShouldBe(Expected(ListDirectedSample.ExpectedOutput));

    [Fact]
    public void Run_WhenValuesAreReadListDirected_ShouldTakeThemApartAndGiveStatusesAsTheReferenceCompilerDoes() =>
        Lines(Program.Value.Run<string>("Report")).ShouldBe(Expected(ListDirectedSample.ExpectedReport));

    [Fact]
    public void Emit_WhenAStatementIsListDirected_ShouldBeginItWithItsUnitAloneAndPassEachItemWithItsType()
    {
        // Arrange
        const string Source =
            """
                  SUBROUTINE SHOW ( UNIT, NAME, N, X, TABLE )
                  INTEGER UNIT, N, TABLE ( 3 ), IOS
                  DOUBLE PRECISION X
                  CHARACTER*(*) NAME
                  WRITE ( UNIT, *, IOSTAT=IOS ) NAME, N + 1, X
                  PRINT *, TABLE
                  READ ( UNIT, * ) NAME, N, X
                  READ ( *, * ) TABLE
                  END
            """;

        // Act
        var file = TranslatedProgram.Translate(Source)[0];

        // Assert
        file.ShouldContain(
            """
                    var writer1_ = _io.BeginListWrite(ProgramUnits.SHOW.Value, *unit);
                    writer1_.Write(name, name_len);
                    writer1_.Write(*n + 1);
                    writer1_.Write(*x);
                    ios = writer1_.End();
                    var writer2_ = _io.BeginListWrite(ProgramUnits.SHOW.Value, 6);
                    writer2_.Write(table, 3);
                    _io.Require(writer2_.End());
                    var reader3_ = _io.BeginListRead(ProgramUnits.SHOW.Value, *unit);
                    reader3_.Read(name, name_len);
                    reader3_.Read(n);
                    reader3_.Read(x);
                    _io.Require(reader3_.End());
                    var reader4_ = _io.BeginListRead(ProgramUnits.SHOW.Value, 5);
                    reader4_.Read(table, 3);
                    _io.Require(reader4_.End());
            """.ReplaceLineEndings("\n"),
            Case.Sensitive);
    }

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');

    // The expected lines, each without the bar that marks its end, and
    // with the empty line the file's last line ending leaves.
    private static string[] Expected(string lines) =>
        [.. lines.ReplaceLineEndings("\n").Split('\n').Select(line => line[..^1]), string.Empty];
}
