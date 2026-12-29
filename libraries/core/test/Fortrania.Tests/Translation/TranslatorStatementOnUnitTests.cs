using Fortrania.Tests.Emit;
using Fortrania.Translation;
using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A statement on a unit that has one not ended, in a translated program:
/// a function in a <c>WRITE</c>'s list that writes to the same unit is
/// refused with the reference compiler's status and the outer statement
/// goes on; and a statement that a <c>STOP</c> in its list leaves
/// unfinished leaves the unit usable for the host's next call. Wherever
/// the context keeps a procedure's local buffers, since the scope that
/// tells a unit its statement is over is not the arena's.
/// </summary>
public sealed class TranslatorStatementOnUnitTests : IDisposable
{
    private const string Source =
        """
              SUBROUTINE NESTED
              INTEGER F, K
              EXTERNAL F
              WRITE (6, '(A,I3)', IOSTAT = K) 'OUTER', F(1)
              WRITE (6, '(A,I6)') 'OUTER STATUS', K
              END
              INTEGER FUNCTION F(N)
              INTEGER N, J
              WRITE (6, '(A,I3)', IOSTAT = J) 'INNER', N
              WRITE (0, '(A,I6)') 'INNER STATUS', J
              F = N + 1
              END
              SUBROUTINE LEAVES(N)
              INTEGER N, G
              EXTERNAL G
              WRITE (6, '(A,I3)') 'LEFT', G(N)
              END
              INTEGER FUNCTION G(N)
              INTEGER N
              IF (N .GT. 0) STOP
              G = N
              END
              SUBROUTINE BUFFERED(N)
              INTEGER N, F, WORK(64), I
              EXTERNAL F
              DO 10 I = 1, 64
                 WORK(I) = I + N
           10 CONTINUE
              WRITE (6, '(A,I4)') 'BUFFERED', WORK(64) + F(1) - 2
              END
        """;

    private const string Driver =
        """
        using Fortrania.Runtime;

        namespace Translated;

        public static unsafe class Driver
        {
            public static string[] Run()
            {
                var results = new System.Collections.Generic.List<string>();
                foreach (var placement in new[] { BufferPlacement.Balanced, BufferPlacement.Stack, BufferPlacement.Arena })
                {
                    using var output = new System.IO.StringWriter();
                    using var error = new System.IO.StringWriter();
                    using var context = new FortranContext(new FortranContextOptions { LocalBufferPlacement = placement }, FortranClock.System, FortranHeap.Native, new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()]));
                    context.IO.Output = output;
                    context.IO.Error = error;
                    context.IO.NewLine = "~";
                    var library = context.GetOrCreate<Example.Toolkit.Core>();
                    library.NESTED();

                    // A STOP in the list of a WRITE to unit 6, which the
                    // host catches before it calls again.
                    var stopped = false;
                    var n = 1;
                    try
                    {
                        library.LEAVES(&n);
                    }
                    catch (FortranStopException)
                    {
                        stopped = true;
                    }

                    n = 0;
                    library.LEAVES(&n);
                    library.BUFFERED(&n);
                    library.NESTED();
                    results.Add($"{placement}|{output}|{error}|{stopped}");
                }

                return [.. results];
            }
        }
        """;

    // What the reference compiler's program writes for NESTED, to the
    // screen and to its error output: the inner statement refused, and
    // the outer one whole.
    private static readonly string[] Nested = ["OUTER  2", "OUTER STATUS     0"];

    private const string Refused = "INNER STATUS  5021";

    private readonly string _root = Path.Combine(AppContext.BaseDirectory, "statement-on-unit-" + Guid.NewGuid().ToString("N"));

    public TranslatorStatementOnUnitTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Run_WhenAFunctionOfAListWritesToTheUnitOfItsStatement_ShouldRefuseItAndLeaveTheUnitUsableAfterAStop()
    {
        // Arrange: translated as a library is.
        var files = Translate();
        var program = TranslatedProgram.FromSources(files.Append(Driver));

        // Act
        var runs = program.Run<string[]>("Run").Select(run => run.Split('|')).ToArray();

        // Assert: the same in every mode. BUFFERED has a place in the
        // arena and writes while F's statement inside it is refused.
        runs.Select(run => run[0]).ShouldBe(["Balanced", "Stack", "Arena"]);
        foreach (var run in runs)
        {
            run[1].Split('~', StringSplitOptions.RemoveEmptyEntries).ShouldBe([.. Nested, "LEFT  0", "BUFFERED  64", .. Nested], run[0]);
            run[2].Split('~', StringSplitOptions.RemoveEmptyEntries).ShouldBe([Refused, Refused, Refused], run[0]);
            run[3].ShouldBe("True", run[0]);
        }
    }

    [Fact]
    public void Translate_WhenAProcedureHoldsAStatementOnAUnit_ShouldGiveItOneScopedMethodAndNoneToOneThatHoldsNone()
    {
        // Act
        var text = string.Concat(Translate());

        // Assert: the procedure as the program calls it asks whether its
        // feature is open, and the one method that enters a call scope has the try.
        text.ShouldContain(
            """
                public void NESTED()
                {
                    if (_context.NeedsCallScope(CallScopeFeatures.UnitDataTransfer, _region))
                    {
                        _NESTED_scoped();
                        return;
                    }
                    _NESTED_core();
                }
            """.ReplaceLineEndings("\n"));
        text.ShouldContain(
            """
                [MethodImpl(MethodImplOptions.NoInlining)]
                private void _NESTED_scoped()
                {
                    // NESTED called with a feature of a call scope it needs not open: a scope is entered, and left however the call ends.
                    var __scope = _context.EnterCallScope(CallScopeFeatures.UnitDataTransfer, _region);
                    try
                    {
                        _NESTED_core();
                    }
                    finally
                    {
                        _context.LeaveCallScope(__scope);
                    }
                }
            """.ReplaceLineEndings("\n"));

        // BUFFERED has buffers in the arena and a statement, and one
        // wrapper for both.
        text.ShouldContain("if (_context.NeedsCallScope(CallScopeFeatures.Arena | CallScopeFeatures.UnitDataTransfer, _region))");
        text.ShouldContain("var __scope = _context.EnterCallScope(CallScopeFeatures.Arena | CallScopeFeatures.UnitDataTransfer, _region);");
        text.Split("private void _BUFFERED_").Length.ShouldBe(2);

        // G holds no statement, its STOP having nothing to write: it is
        // one method, as it was.
        text.ShouldNotContain("_G_scoped");
        text.ShouldNotContain("_G_core");
    }

    private string[] Translate()
    {
        Directory.CreateDirectory(Path.Combine(_root, "core"));
        File.WriteAllText(Path.Combine(_root, "core", "units.f"), Source);
        var result = Translator.Run(
            [
                new TranslationProject
                {
                    Name = "Example.Toolkit",
                    Settings =
                    [
                        new TranslationOptions
                        {
                            Folder = _root,
                            Output = "out/Example.Toolkit",
                            Sources = [new TranslationOptions.SourceOptions { Name = "Core", Files = [new TranslationOptions.FileOptions { Paths = ["core/*.f"] }] }],
                        },
                    ],
                    Summary = Path.Combine(_root, "out", "Example.Toolkit", ProjectSummary.GetFileName("Example.Toolkit")),
                },
            ],
            new TranslationRunOptions());
        result.Messages.Where(message => message.IsError).ShouldBeEmpty();
        return [.. Directory.GetFiles(Path.Combine(_root, "out"), "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText).Select(text => text.ReplaceLineEndings("\n"))];
    }
}
