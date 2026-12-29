using Fortrania.Tests.Emit;
using Fortrania.Translation;
using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// A host's method that a translated procedure calls through an argument,
/// and that calls back into the library while the procedure runs: the
/// procedure it calls is given a call scope of its own, so that its buffers do
/// not lie where the running procedure's do, and a statement it leaves
/// unfinished does not keep its unit after it. Wherever the context
/// keeps a procedure's local buffers.
/// </summary>
public sealed class TranslatorHostReentryTests : IDisposable
{
    private const string Source =
        """
              SUBROUTINE OUTER(CB, R)
              EXTERNAL CB
              INTEGER R, W(64), I
              DO 10 I = 1, 64
                 W(I) = I
           10 CONTINUE
              CALL CB
              R = 0
              DO 20 I = 1, 64
                 R = R + W(I)
           20 CONTINUE
              END
              SUBROUTINE INNER(R)
              INTEGER R, V(64), I
              DO 10 I = 1, 64
                 V(I) = -1
           10 CONTINUE
              R = V(64)
              END
              SUBROUTINE WRITES(CB)
              EXTERNAL CB
              WRITE (6, '(A)') 'BEFORE'
              CALL CB
              WRITE (6, '(A)') 'AFTER'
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
              SUBROUTINE LISTED(CB)
              INTEGER CB
              EXTERNAL CB
              WRITE (6, '(A,I3)') 'LISTED', CB()
              END
              SUBROUTINE PLAIN
              WRITE (6, '(A)') 'PLAIN'
              END
              SUBROUTINE SHOWS(R)
              INTEGER R, W(64), I
              DO 10 I = 1, 64
                 W(I) = I
           10 CONTINUE
              WRITE (6, '(A)') 'SHOWN'
              R = 0
              DO 20 I = 1, 64
                 R = R + W(I)
           20 CONTINUE
              END
        """;

    private const string Driver =
        """
        using Fortrania.Runtime;

        namespace Translated;

        public static unsafe class Driver
        {
            private static void CallInner(object target)
            {
                var r = 0;
                ((Example.Toolkit.Core)target).INNER(&r);
            }

            private static void CatchAStop(object target)
            {
                var n = 1;
                try
                {
                    ((Example.Toolkit.Core)target).LEAVES(&n);
                }
                catch (FortranStopException)
                {
                }
            }

            private static int WriteWhileListed(object target)
            {
                ((Example.Toolkit.Core)target).PLAIN();
                return 7;
            }

            // A host's writer for the screen that calls into the library as
            // it is written to, once.
            private sealed class CallingWriter(Example.Toolkit.Core library) : System.IO.StringWriter
            {
                private bool _hasCalled;

                public override void Write(char value)
                {
                    Call();
                    base.Write(value);
                }

                public override void Write(char[] buffer, int index, int count)
                {
                    Call();
                    base.Write(buffer, index, count);
                }

                public override void Write(System.ReadOnlySpan<char> buffer)
                {
                    Call();
                    base.Write(buffer);
                }

                public override void Write(string? value)
                {
                    Call();
                    base.Write(value);
                }

                private void Call()
                {
                    if (!_hasCalled)
                    {
                        _hasCalled = true;
                        var r = 0;
                        library.INNER(&r);
                    }
                }
            }

            public static string[] RunWriter()
            {
                var results = new System.Collections.Generic.List<string>();
                foreach (var placement in new[] { BufferPlacement.Balanced, BufferPlacement.Stack, BufferPlacement.Arena })
                {
                    using var context = new FortranContext(new FortranContextOptions { LocalBufferPlacement = placement }, FortranClock.System, FortranHeap.Native, new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()]));
                    var library = context.GetOrCreate<Example.Toolkit.Core>();
                    using var output = new CallingWriter(library);
                    context.IO.Output = output;
                    context.IO.NewLine = "~";
                    var sum = 0;
                    library.SHOWS(&sum);
                    results.Add($"{placement}|{sum}|{output}|{context.StaticLayoutArena.Depth}");
                }

                return [.. results];
            }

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
                    var sum = 0;
                    library.OUTER(&CallInner, library, &sum);
                    var after = "no error";
                    try
                    {
                        library.WRITES(&CatchAStop, library);
                    }
                    catch (System.Exception thrown)
                    {
                        after = thrown.GetType().Name + ": " + thrown.Message;
                    }

                    var listed = "no error";
                    try
                    {
                        library.LISTED(&WriteWhileListed, library);
                    }
                    catch (System.Exception thrown)
                    {
                        listed = thrown.GetType().Name + ": " + thrown.Message;
                    }

                    results.Add($"{placement}|{sum}|{output}|{after}|{listed}|{context.StaticLayoutArena.Depth}");
                }

                return [.. results];
            }
        }
        """;

    private readonly string _root = Path.Combine(AppContext.BaseDirectory, "host-reentry-" + Guid.NewGuid().ToString("N"));

    public TranslatorHostReentryTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Run_WhenAHostsMethodCalledThroughAnArgumentCallsBackIntoTheLibrary_ShouldGiveTheCallItsOwnCallScope()
    {
        // Arrange: translated as a library is.
        var files = Translate();
        var program = TranslatedProgram.FromSources(files.Append(Driver));

        // Act
        var runs = program.Run<string[]>("Run").Select(run => run.Split('|')).ToArray();

        // Assert: the same in every mode.
        runs.Select(run => run[0]).ShouldBe(["Balanced", "Stack", "Arena"]);
        foreach (var run in runs)
        {
            // OUTER's array is its own after INNER, which the layout gave
            // the same place, ran inside the call OUTER made.
            run[1].ShouldBe("2080", run[0]);

            // A statement that a STOP left unfinished inside the host's
            // method leaves the unit to the procedure that goes on.
            run[2].ShouldBe("BEFORE~AFTER~", run[0]);
            run[3].ShouldBe("no error", run[0]);

            // A statement on the unit of a statement that is running is
            // refused still, a scope of its own or not.
            run[4].ShouldBe("FortranIOException: Unit 6 has a statement that is not ended, and cannot be given another.", run[0]);
            run[5].ShouldBe("0", run[0]);
        }
    }

    [Fact]
    public void Run_WhenAHostsWriterCallsBackIntoTheLibraryAsAStatementWritesToIt_ShouldGiveTheCallItsOwnCallScope()
    {
        // Arrange: translated as a library is.
        var program = TranslatedProgram.FromSources(Translate().Append(Driver));

        // Act
        var runs = program.Run<string[]>("RunWriter").Select(run => run.Split('|')).ToArray();

        // Assert: SHOWS' array is its own after INNER, which the layout
        // gave the same place, ran inside the statement SHOWS wrote; the
        // same in every mode.
        runs.Select(run => run[0]).ShouldBe(["Balanced", "Stack", "Arena"]);
        foreach (var run in runs)
        {
            run[1].ShouldBe("2080", run[0]);
            run[2].ShouldBe("SHOWN~", run[0]);
            run[3].ShouldBe("0", run[0]);
        }
    }

    [Fact]
    public void Translate_WhenAProcedureCallsThroughAnArgument_ShouldSuspendTheCallScopeAndResumeIt()
    {
        // Act
        var text = string.Join("\n", Translate());

        // Assert: a subroutine, and a function in a statement's list.
        text.ShouldContain("cb(_context.SuspendCallScope(cb_target));\n        _context.ResumeCallScope();");
        text.ShouldContain("_context.ResumeCallScope(cb(_context.SuspendCallScope(cb_target)))");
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
