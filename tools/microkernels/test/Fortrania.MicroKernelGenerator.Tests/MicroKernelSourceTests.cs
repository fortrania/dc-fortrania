using Fortrania.Runtime;
using Shouldly;

namespace Fortrania.MicroKernelGenerator.Tests;

/// <summary>
/// The micro-kernels in the runtime's tree against what the generator
/// writes, so that the file is never changed by hand nor left behind a
/// change to the generator or to the shapes.
/// </summary>
public class MicroKernelSourceTests
{
    private const string GeneratedFile = "libraries/core/src/Fortrania.Runtime/FortranKernel.MicroKernels.g.cs";

    [Fact]
    public void Write_WhenGivenTheRuntimesTiles_ShouldBeTheFileInTheTree()
    {
        // Arrange: line endings as git leaves them on this system.
        var inTree = File.ReadAllText(GetPath(GeneratedFile)).ReplaceLineEndings("\n");

        // Act
        var written = MicroKernelSource.Write(MicroKernelShape.Tiles);

        // Assert
        inTree.ShouldBe(written, $"The micro-kernels are not what the generator writes; from the repository root: {MicroKernelSource.Command}");
    }

    [Fact]
    public void Write_WhenGivenATile_ShouldWriteItAndTheThreeThatTakeWhatItLeaves()
    {
        // Arrange
        var tile = new MicroKernelShape(MicroKernelShape.VectorKind.Natural, 3, 4);

        // Act
        var written = MicroKernelSource.Write([tile]);

        // Assert
        written.ShouldContain("void AddNatural3By4<T, TArithmetic>(");
        written.ShouldContain("void AddNatural1By4<T, TArithmetic>(");
        written.ShouldContain("void AddNatural3By1<T, TArithmetic>(");
        written.ShouldContain("void AddNatural1By1<T, TArithmetic>(");
        written.ShouldContain("s2x3 = TArithmetic.MultiplyAdd(a2, b3, s2x3);");
        written.ShouldNotContain("s3x0");
    }

    // The full path of a file of the repository, found above the tests by
    // what lies at its root.
    private static string GetPath(string path)
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "FEATURES.md")) && Directory.Exists(Path.Combine(folder.FullName, "libraries")))
            {
                return Path.Combine([folder.FullName, .. path.Split('/')]);
            }
        }

        throw new InvalidOperationException("The root of the repository was not found above the tests.");
    }
}
