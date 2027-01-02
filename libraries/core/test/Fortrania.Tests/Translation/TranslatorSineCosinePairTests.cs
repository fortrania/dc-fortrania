using Fortrania.Tests.Emit;
using Fortrania.Translation;
using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// The sine and the cosine of one angle in double precision, which the
/// translation works out at once where the two stand in assignments that
/// follow one another and nothing between them changes the angle.
/// </summary>
public sealed class TranslatorSineCosinePairTests : IDisposable
{
    // A driver for a library Core of the project Example.Toolkit: each test
    // gives the statements of its Run.
    private const string DriverShell =
        """
        using Fortrania.Runtime;

        namespace Translated;

        public static unsafe class Driver
        {
            public static double[] Run()
            {
                using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()]));
                var core = context.GetOrCreate<Example.Toolkit.Core>();
                BODY
            }
        }
        """;

    private readonly string _root = Path.Combine(AppContext.BaseDirectory, "pairs-" + Guid.NewGuid().ToString("N"));

    public TranslatorSineCosinePairTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Run_WhenTheSineAndTheCosineOfOneAngleAreAssignedOneAfterTheOther_ShouldWorkBothOutAtOnce()
    {
        // Arrange: the rotation of a point, as a program writes it.
        Put("core/turn.f", """
                  SUBROUTINE TURN ( ANGLE, X, Y )
                  DOUBLE PRECISION ANGLE, X, Y, S, C, T
                  S = SIN ( ANGLE )
            C     The cosine of the same angle.
                  C = COS ( ANGLE )
                  T = C * X - S * Y
                  Y = S * X + C * Y
                  X = T
                  END
            """);
        const string Body =
            """
            double angle = -96.5, x = 1, y = 0;
            core.TURN(&angle, &x, &y);
            return [x, Fortran.Cos(angle), y, Fortran.Sin(angle)];
            """;

        // Act
        var result = Translate();

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        var text = Text("TURN.g.cs");
        text.ShouldContain("var sinCos = SinCos(angle_value);\n        s = sinCos.Sin;");
        text.ShouldContain("c = sinCos.Cos;");
        text.ShouldNotContain(" Sin(angle_value)");
        text.ShouldNotContain(" Cos(angle_value)");
        var values = Run(Body);
        values[0].ShouldBe(values[1]);
        values[2].ShouldBe(values[3]);
    }

    [Fact]
    public void Run_WhenOneStatementTakesTheSineAndTheCosineOfTwoAngles_ShouldWorkEachAngleOutOnceAndLeaveALoneFunctionAsItIs()
    {
        // Arrange: two angles in one statement, each with both functions,
        // and a sine of a third that has no cosine beside it.
        Put("core/mix.f", """
                  SUBROUTINE MIX ( A, B, R )
                  DOUBLE PRECISION A, B, R
                  R = SIN ( A ) * COS ( B ) + COS ( A ) * SIN ( B )
                 .  + SIN ( 2 * A + B )
                  END
            """);
        const string Body =
            """
            double a = 0.5, b = 1e22, r = 0;
            core.MIX(&a, &b, &r);
            return [r, Fortran.Sin(a) * Fortran.Cos(b) + Fortran.Cos(a) * Fortran.Sin(b) + Fortran.Sin(2 * a + b)];
            """;

        // Act
        var result = Translate();

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        var text = Text("MIX.g.cs");
        text.ShouldContain("var sinCos = SinCos(a_value);\n        var sinCos2 = SinCos(b_value);");
        text.ShouldContain("sinCos.Sin * sinCos2.Cos + sinCos.Cos * sinCos2.Sin + Sin(2 * a_value + b_value)");
        var values = Run(Body);
        values[0].ShouldBe(values[1]);
    }

    [Fact]
    public void Run_WhenTheAngleIsAssignedBetweenItsSineAndItsCosine_ShouldWorkEachOutWhereItStands()
    {
        // Arrange: the angle is given its own sine, and the cosine after
        // it is of that.
        Put("core/twice.f", """
                  SUBROUTINE TWICE ( A, C )
                  DOUBLE PRECISION A, C
                  A = SIN ( A )
                  C = COS ( A )
                  END
            """);
        const string Body =
            """
            double a = 0.5, c = 0;
            core.TWICE(&a, &c);
            return [a, Fortran.Sin(0.5), c, Fortran.Cos(Fortran.Sin(0.5))];
            """;

        // Act
        var result = Translate();

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        Text("TWICE.g.cs").ShouldNotContain("SinCos");
        var values = Run(Body);
        values[0].ShouldBe(values[1]);
        values[2].ShouldBe(values[3]);
    }

    [Fact]
    public void Run_WhenAProcedureIsCalledBetweenTheSineAndTheCosine_ShouldWorkEachOutWhereItStands()
    {
        // Arrange: a subroutine called between the two changes the angle,
        // and so does a function in an assignment between two others.
        Put("core/between.f", """
                  SUBROUTINE HALVE ( A )
                  DOUBLE PRECISION A
                  A = A / 2
                  END

                  DOUBLE PRECISION FUNCTION HALVED ( A )
                  DOUBLE PRECISION A
                  A = A / 2
                  HALVED = A
                  END

                  SUBROUTINE BETWEN ( START, S, C )
                  DOUBLE PRECISION START, S, C, A
                  A = START
                  S = SIN ( A )
                  CALL HALVE ( A )
                  C = COS ( A )
                  END

                  SUBROUTINE WITHIN ( START, S, C )
                  DOUBLE PRECISION START, S, C, A, T, HALVED
                  A = START
                  S = SIN ( A )
                  T = HALVED ( A )
                  C = COS ( A ) + T
                  END
            """);
        const string Body =
            """
            double start = 3, s = 0, c = 0, s2 = 0, c2 = 0;
            core.BETWEN(&start, &s, &c);
            core.WITHIN(&start, &s2, &c2);
            return [s, Fortran.Sin(3.0), c, Fortran.Cos(1.5), s2, c2, Fortran.Cos(1.5) + 1.5];
            """;

        // Act
        var result = Translate();

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        Text("BETWEN.g.cs").ShouldNotContain("SinCos");
        Text("WITHIN.g.cs").ShouldNotContain("SinCos");
        var values = Run(Body);
        values[0].ShouldBe(values[1]);
        values[2].ShouldBe(values[3]);
        values[4].ShouldBe(values[1]);
        values[5].ShouldBe(values[6]);
    }

    [Fact]
    public void Run_WhenTheAngleIsAnElementOfAnArray_ShouldWorkEachOutWhereItStands()
    {
        // Arrange: an angle behind an address, which is no local of the
        // method.
        Put("core/others.f", """
                  SUBROUTINE OTHERS ( V, R )
                  DOUBLE PRECISION V(2), R(2)
                  R(1) = SIN ( V(2) )
                  R(2) = COS ( V(2) )
                  END
            """);
        const string Body =
            """
            double* v = stackalloc double[] { 0, 0.5 };
            double* r = stackalloc double[2];
            core.OTHERS(v, r);
            return [r[0], Fortran.Sin(0.5), r[1], Fortran.Cos(0.5)];
            """;

        // Act
        var result = Translate();

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        Text("OTHERS.g.cs").ShouldNotContain("SinCos");
        var values = Run(Body);
        values[0].ShouldBe(values[1]);
        values[2].ShouldBe(values[3]);
    }

    [Fact]
    public void Run_WhenTheAngleIsInSinglePrecision_ShouldWorkBothOutAtOnceInThatPrecision()
    {
        // Arrange: the sine and the cosine of single precision are the
        // runtime's too, and so is the function that gives both.
        Put("core/singles.f", """
                  SUBROUTINE SINGLES ( F, S, C )
                  REAL F, S, C, A
                  A = F
                  S = SIN ( A )
                  C = COS ( A )
                  END
            """);
        const string Body =
            """
            float f = 0.5f;
            float s = 0;
            float c = 0;
            core.SINGLES(&f, &s, &c);
            return [s, Fortran.Sin(0.5f), c, Fortran.Cos(0.5f)];
            """;

        // Act
        var result = Translate();

        // Assert
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        Text("SINGLES.g.cs").ShouldContain("SinCos");
        var values = Run(Body);
        values[0].ShouldBe(values[1]);
        values[2].ShouldBe(values[3]);
    }

    private TranslationProject Project(string name, string output, string source, string files) => new()
    {
        Name = name,
        Settings =
        [
            new TranslationOptions
            {
                Folder = _root,
                Output = output,
                Sources = [new TranslationOptions.SourceOptions { Name = source, Files = [new TranslationOptions.FileOptions { Paths = [files] }] }],
            },
        ],
        Summary = Path.Combine(_root, output, ProjectSummary.GetFileName(name)),
    };

    private TranslationResult Translate() =>
        Translator.Run(Project("Example.Toolkit", "out", "Core", "core/*.f"), new TranslationRunOptions());

    private double[] Run(string body) => TranslatedProgram
        .FromFolder(Path.Combine(_root, "out"), DriverShell.Replace("BODY", body, StringComparison.Ordinal))
        .Run<double[]>("Run");

    private void Put(string path, string text)
    {
        var full = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    // A file of the library's translation.
    private string Text(string name) =>
        File.ReadAllText(Path.Combine(_root, "out", Translator.GeneratedFolder, "Core", name)).ReplaceLineEndings("\n");
}
