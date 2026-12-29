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
                    var __writer1 = _io.BeginListWrite(ProgramUnits.SHOW.Value, *unit);
                    __writer1.Write(name, name_len);
                    __writer1.Write(*n + 1);
                    __writer1.Write(*x);
                    ios = __writer1.End();
                    var __writer2 = _io.BeginListWrite(ProgramUnits.SHOW.Value, 6);
                    __writer2.Write(table, 3);
                    _io.Require(__writer2.End());
                    var __reader3 = _io.BeginListRead(ProgramUnits.SHOW.Value, *unit);
                    __reader3.Read(name, name_len);
                    __reader3.Read(n);
                    __reader3.Read(x);
                    _io.Require(__reader3.End());
                    var __reader4 = _io.BeginListRead(ProgramUnits.SHOW.Value, 5);
                    __reader4.Read(table, 3);
                    _io.Require(__reader4.End());
            """.ReplaceLineEndings("\n"),
            Case.Sensitive);
    }

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');

    // The expected lines, each without the bar that marks its end, and
    // with the empty line the file's last line ending leaves.
    private static string[] Expected(string lines) =>
        [.. lines.ReplaceLineEndings("\n").Split('\n').Select(line => line[..^1]), string.Empty];
}
