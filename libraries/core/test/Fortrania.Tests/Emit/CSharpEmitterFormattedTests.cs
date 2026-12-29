using Fortrania.Emit;
using Shouldly;

namespace Fortrania.Tests.Emit;

/// <summary>
/// Runs the translated sample of text written and read by formats, and
/// sets what it wrote against what the reference compiler's program wrote.
/// </summary>
public class CSharpEmitterFormattedTests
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
                        library.FMTOUT(file, name.Length);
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
                        library.FMTIN(file, name.Length, report, log.Length);
                    }
                }

                return TakeText(path);
            }
        """;

    private static readonly Lazy<TranslatedProgram> Program = new(() => TranslatedProgram.Compile(FormattedSample.Source, Driver));

    [Fact]
    public void Run_WhenValuesAreWrittenByFormats_ShouldWriteEveryLineAsTheReferenceCompilerDoes() =>
        Lines(Program.Value.Run<string>("Output")).ShouldBe(Expected(FormattedSample.ExpectedOutput));

    [Fact]
    public void Run_WhenTextIsReadByFormats_ShouldReadGiveStatusesAndPositionAsTheReferenceCompilerDoes() =>
        Lines(Program.Value.Run<string>("Report")).ShouldBe(Expected(FormattedSample.ExpectedReport));

    [Fact]
    public void Emit_WhenAStatementTransfersTextByAFormat_ShouldPassTheFormatAndEachItemWithItsType()
    {
        // Arrange
        const string Source =
            """
                  SUBROUTINE SHOW ( UNIT, NAME, N, X, FLAG, TABLE, WORDS, F )
                  INTEGER UNIT, N, TABLE ( 3 ), IOS
                  DOUBLE PRECISION X
                  LOGICAL FLAG
                  CHARACTER*(*) NAME, WORDS ( 2 ), F
                  CHARACTER*4 TAG
                  WRITE ( UNIT, '(A,I4)', IOSTAT=IOS ) TAG // ':', N + 1
                  WRITE ( *, F ) X, FLAG, TABLE, WORDS
                  PRINT '(A)', NAME
                  READ ( UNIT, '(A,I4,F8.2,L2)' ) NAME ( 2:3 ), N, X, FLAG
                  READ ( *, '(3I4,2A)' ) TABLE, WORDS
                  END
            """;

        // Act
        var file = TranslatedProgram.Translate(Source)[0];

        // Assert
        file.ShouldContain(
            """
                    var __writer1 = _io.BeginFormattedWrite(ProgramUnits.SHOW.Value, *unit, "(A,I4)"u8);
                    __writer1.Write(Concat(__s1, 5).Add(tag, 4).Add(AddrOf(":"u8), 1).End(&__i1), __i1);
                    __writer1.Write(*n + 1);
                    ios = __writer1.End();
                    var __writer2 = _io.BeginFormattedWrite(ProgramUnits.SHOW.Value, 6, new ReadOnlySpan<byte>(f, f_len));
                    __writer2.Write(*x);
                    __writer2.Write(*flag != 0);
                    __writer2.Write(table, 3);
                    __writer2.Write(words, words_len, 2);
                    _io.Require(__writer2.End());
                    var __writer3 = _io.BeginFormattedWrite(ProgramUnits.SHOW.Value, 6, "(A)"u8);
                    __writer3.Write(name, name_len);
                    _io.Require(__writer3.End());
                    var __reader4 = _io.BeginFormattedRead(ProgramUnits.SHOW.Value, *unit, "(A,I4,F8.2,L2)"u8);
                    __reader4.Read(name + 1, 2);
                    __reader4.Read(n);
                    __reader4.Read(x);
                    __reader4.ReadLogical(flag);
                    _io.Require(__reader4.End());
                    var __reader5 = _io.BeginFormattedRead(ProgramUnits.SHOW.Value, 5, "(3I4,2A)"u8);
                    __reader5.Read(table, 3);
                    __reader5.Read(words, words_len, 2);
                    _io.Require(__reader5.End());
            """.ReplaceLineEndings("\n"),
            Case.Sensitive);
    }

    [Theory]
    [InlineData("      SUBROUTINE S ( C )|      CHARACTER*8 C|      WRITE ( 9, *, REC=2 ) C|      END", "Line 3: a record number in list-directed input or output, or on a character variable cannot be translated yet.")]
    [InlineData("      SUBROUTINE S ( C )|      CHARACTER*8 C|      WRITE ( C, '(I2)', REC=2 ) 5|      END", "Line 3: a record number in list-directed input or output, or on a character variable cannot be translated yet.")]
    public void Emit_WhenAStatementIsOfAKindNotTranslatedYet_ShouldSayWhatAndWhere(string source, string message)
    {
        // Act & Assert
        Should.Throw<FortranUnsupportedConstructException>(() => TranslatedProgram.Translate(source.Replace('|', '\n')))
            .Message.ShouldBe(message);
    }

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');

    // The expected lines, each without the bar that marks its end, and
    // with the empty line the file's last line ending leaves.
    private static string[] Expected(string lines) =>
        [.. lines.ReplaceLineEndings("\n").Split('\n').Select(line => line[..^1]), string.Empty];
}
