using Fortrania.Tests.Emit;
using Fortrania.Translation;
using Shouldly;

namespace Fortrania.Tests.Translation;

/// <summary>
/// Common blocks in a project that is translated whole: two libraries of
/// the project share the block of a name, and units that take different
/// amounts of a named block are said.
/// </summary>
public sealed class TranslatorCommonBlockTests : IDisposable
{
    private const string Driver =
        """
        using Fortrania.Runtime;

        namespace Translated;

        public static unsafe class Driver
        {
            public static double[] Run()
            {
                using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()]));
                var core = context.GetOrCreate<Example.Toolkit.Core>();
                var extra = context.GetOrCreate<Example.Toolkit.Extra>();
                var given = 2.5;
                var r = new double[3];
                core.PUT(&given);
                fixed (double* address = r)
                {
                    extra.GET(address);
                }

                return r;
            }
        }
        """;

    private readonly string _root = Path.Combine(AppContext.BaseDirectory, "common-" + Guid.NewGuid().ToString("N"));

    public TranslatorCommonBlockTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Run_WhenTwoLibrariesOfAProjectNameABlock_ShouldShareItAndSayThatTheyTakeDifferentAmountsOfIt()
    {
        // Arrange: neither library calls the other, and the second takes
        // more of the block than the first, which is made before it.
        Put("core/put.f", """
                  SUBROUTINE PUT ( V )
                  DOUBLE PRECISION V, HELD, LOCAL(2000)
                  COMMON /SHARED/ HELD
                  COMMON // COUNT
                  LOCAL(1) = V
                  HELD = LOCAL(1)
                  COUNT = COUNT + 1.0
                  END
            """);
        Put("extra/get.f", """
                  SUBROUTINE GET ( R )
                  DOUBLE PRECISION R(3), HELD, MORE
                  REAL COUNT, UNUSED(8)
                  COMMON /SHARED/ HELD, MORE
                  COMMON // COUNT, UNUSED
                  R(1) = HELD
                  R(2) = MORE
                  R(3) = COUNT
                  END
            """);
        var project = new TranslationProject
        {
            Name = "Example.Toolkit",
            Settings =
            [
                new TranslationOptions
                {
                    Folder = _root,
                    Output = "out",
                    Sources =
                    [
                        new TranslationOptions.SourceOptions { Name = "Core", Files = [new TranslationOptions.FileOptions { Paths = ["core/*.f"] }] },
                        new TranslationOptions.SourceOptions { Name = "Extra", Files = [new TranslationOptions.FileOptions { Paths = ["extra/*.f"] }] },
                    ],
                },
            ],
            Summary = Path.Combine(_root, "out", ProjectSummary.GetFileName("Example.Toolkit")),
        };

        // Act
        var result = Translator.Run(project, new TranslationRunOptions());

        // Assert: blank common is as large as each unit takes it, and
        // nothing is said of it.
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        result.Messages.ShouldHaveSingleItem().Text.ShouldBe(
            "PUT takes 8 bytes of the common block SHARED, and GET takes 16; the block is given the larger size.");
        TranslatedProgram
            .FromFolder(Path.Combine(_root, "out"), Driver)
            .Run<double[]>("Run")
            .ShouldBe([2.5, 0.0, 1.0]);
    }

    [Fact]
    public void Run_WhenTwoProjectsNameABlockAndEachGivesItFirstValues_ShouldGiveEachAssemblyItsOwnBlock()
    {
        // Arrange: a library and a program that calls it, each with a
        // block SHARED of its own and a block data subprogram for it, and
        // each with a buffer, so that the program's region is laid out
        // after the library's.
        Put("core/lib.f", """
                  BLOCK DATA LIBSET
                  INTEGER N
                  COMMON /SHARED/ N
                  DATA N / 7 /
                  END
                  INTEGER FUNCTION GETN ( )
                  INTEGER N
                  DOUBLE PRECISION W(2000)
                  COMMON /SHARED/ N
                  W(1) = N
                  GETN = INT ( W(1) )
                  END
            """);
        Put("tool/main.f", """
                  BLOCK DATA TOOLSET
                  INTEGER M
                  COMMON /SHARED/ M
                  DATA M / 3 /
                  END
                  INTEGER FUNCTION BOTH ( )
                  INTEGER M, GETN
                  EXTERNAL GETN
                  DOUBLE PRECISION W(2000)
                  COMMON /SHARED/ M
                  W(1) = M
                  BOTH = 10 * INT ( W(1) ) + GETN ( )
                  END
            """);
        TranslationProject Project(string name, string source, string files) => new()
        {
            Name = name,
            Settings =
            [
                new TranslationOptions
                {
                    Folder = _root,
                    Output = "out/" + name,
                    Sources = [new TranslationOptions.SourceOptions { Name = source, Files = [new TranslationOptions.FileOptions { Paths = [files] }] }],
                },
            ],
            Summary = Path.Combine(_root, "out", name, ProjectSummary.GetFileName(name)),
        };
        const string BothDriver =
            """
            using Fortrania.Runtime;

            namespace Translated;

            public static class Driver
            {
                public static int Run()
                {
                    using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()]));
                    return context.GetOrCreate<Example.Tool.ToolMain>().BOTH();
                }
            }
            """;

        // Act
        var result = Translator.Run([Project("Example.Toolkit", "Core", "core/*.f"), Project("Example.Tool", "ToolMain", "tool/*.f")], new TranslationRunOptions());

        // Assert: the class says its own name where it declares the block
        // and asks for its region, and names a class of the project it
        // calls into; neither names an assembly.
        result.Succeeded.ShouldBeTrue(string.Join('\n', result.Messages));
        var tool = File.ReadAllText(Path.Combine(_root, "out/Example.Tool/Generated/ToolMain/ToolMain.g.cs"));
        tool.ShouldContain("_common_SHARED = context.SharedMemory.DeclareCommonBlock<ToolMain>(\"SHARED\", 4, &_blockData_TOOLSET_SHARED);");
        tool.ShouldContain("context.StaticLayoutArena.Register<ToolMain>(");
        tool.ShouldContain(", [typeof(global::Example.Toolkit.Core)], ");
        tool.ShouldNotContain("\"Example.Tool");
        TranslatedProgram.FromFolder(Path.Combine(_root, "out"), BothDriver).Run<int>("Run").ShouldBe(37);
    }

    [Fact]
    public void Run_WhenTwoBlockDataSubprogramsHaveValuesForOneBlock_ShouldRefuseTheSecond()
    {
        // Arrange
        Put("core/one.f", "      BLOCK DATA ONE|      INTEGER N|      COMMON /SHARED/ N|      DATA N / 1 /|      END|".Replace('|', (char)10));
        Put("core/two.f", "      BLOCK DATA TWO|      INTEGER N|      COMMON /SHARED/ N|      DATA N / 2 /|      END|".Replace('|', (char)10));
        var project = new TranslationProject
        {
            Name = "Example.Toolkit",
            Settings =
            [
                new TranslationOptions
                {
                    Folder = _root,
                    Output = "out",
                    Sources = [new TranslationOptions.SourceOptions { Name = "Core", Files = [new TranslationOptions.FileOptions { Paths = ["core/*.f"] }] }],
                },
            ],
            Summary = Path.Combine(_root, "out", ProjectSummary.GetFileName("Example.Toolkit")),
        };

        // Act
        var result = Translator.Run(project, new TranslationRunOptions());

        // Assert
        result.Succeeded.ShouldBeFalse();
        result.Messages.ShouldHaveSingleItem().Text.ShouldBe(
            "TWO gives the common block SHARED its first values, and ONE does too; a block has them from one block data subprogram.");
    }

    private void Put(string path, string text)
    {
        var full = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }
}
