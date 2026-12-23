using Dracocephalum.Numerics.Kernels;
using Shouldly;

namespace Fortrania.MicroKernelGenerator.Tests;

/// <summary>
/// The micro-kernels in the runtime's tree against what the generator
/// writes, so that the file is never changed by hand nor left behind a
/// change to the generator or to the shapes.
/// </summary>
public class MicroKernelSourceTests
{
    [Fact]
    public void Write_WhenGivenTheRuntimesTiles_ShouldBeTheFileInTheTree()
    {
        // Arrange: line endings as git leaves them on this system.
        var inTree = File.ReadAllText(GetPath(MicroKernelSource.GeneratedFile)).ReplaceLineEndings("\n");

        // Act
        var written = MicroKernelSource.Write(MicroKernelShape.Tiles);

        // Assert
        inTree.ShouldBe(written, $"The micro-kernels are not what the generator writes; from the repository root: {MicroKernelSource.Command}");
    }

    [Fact]
    public void Write_WhenGivenTheRuntimesTilesForOrders_ShouldBeTheFileInTheTree()
    {
        // Arrange: line endings as git leaves them on this system.
        var inTree = File.ReadAllText(GetPath(OrderedMicroKernelSource.GeneratedFile)).ReplaceLineEndings("\n");

        // Act
        var written = OrderedMicroKernelSource.Write(MicroKernelShape.OrderedTiles, MicroKernelShape.OrderedInPlaceTiles);

        // Assert
        inTree.ShouldBe(written, $"The micro-kernels for orders are not what the generator writes; from the repository root: {OrderedMicroKernelSource.Command}");
    }

    [Fact]
    public void Write_WhenGivenATileForOrders_ShouldWriteOneKernelForTiersAndOneForACascade()
    {
        // Arrange
        var tile = new MicroKernelShape(MicroKernelShape.VectorKind.Bits512, 2, 14);

        // Act
        var written = OrderedMicroKernelSource.Write([tile], [new MicroKernelShape(MicroKernelShape.VectorKind.Bits256, 2, 4)]);

        // Assert
        written.ShouldContain("void AddTiers2By14Of512<T, TArithmetic>(");
        written.ShouldContain("void AddCascade2By14Of512<T, TArithmetic>(");
        written.ShouldContain("s1x13 = TArithmetic.MultiplyAdd(a1, b13, s1x13);");
        written.ShouldNotContain("s2x0");
        written.ShouldNotContain("b14");
        written.ShouldContain("void AddTiersInPlace2By4Of256<T, TArithmetic>(");
        written.ShouldContain("void AddCascadeInPlace1By1Of256<T, TArithmetic>(");
        written.ShouldContain("var b3 = Vector256.Create(right3[step]);");
    }

    [Fact]
    public void Write_WhenGivenATile_ShouldWriteItAndTheThreeThatTakeWhatItLeaves()
    {
        // Arrange
        var tile = new MicroKernelShape(MicroKernelShape.VectorKind.Bits256, 3, 4);

        // Act
        var written = MicroKernelSource.Write([tile]);

        // Assert
        written.ShouldContain("void Add3By4Of256<T, TArithmetic>(");
        written.ShouldContain("void Add1By4Of256<T, TArithmetic>(");
        written.ShouldContain("void Add3By1Of256<T, TArithmetic>(");
        written.ShouldContain("void Add1By1Of256<T, TArithmetic>(");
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
