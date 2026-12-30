using System.Text;
using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The folder a context takes a file from where the program names it
/// without its folder in full: the context's own, given by its options or
/// read from the process once, and not wherever the process is when a
/// statement runs.
/// </summary>
public sealed unsafe class FortranContextWorkingDirectoryTests : IDisposable
{
    private readonly string _folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N"))).FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void WorkingDirectory_WhenTheOptionsGiveNone_ShouldBeTheFolderTheProcessIsIn()
    {
        // Arrange & Act
        using var sut = CreateContext(new FortranContextOptions());

        // Assert
        sut.WorkingDirectory.ShouldBe(Environment.CurrentDirectory);
        sut.IO.WorkingDirectory.ShouldBe(Environment.CurrentDirectory);
    }

    [Fact]
    public void WorkingDirectory_WhenTheOptionsGiveOneThatIsNotFull_ShouldBeMadeFull()
    {
        // Arrange & Act
        using var sut = CreateContext(new FortranContextOptions { WorkingDirectory = Path.Combine("some", "..", "folder") });

        // Assert
        sut.WorkingDirectory.ShouldBe(Path.Combine(Environment.CurrentDirectory, "folder"));
    }

    [Fact]
    public void Open_WhenTheNameIsNotFull_ShouldTakeTheFileFromTheContextsFolder()
    {
        // Arrange
        var name = Guid.NewGuid().ToString("N") + ".txt";
        using var sut = CreateContext(new FortranContextOptions { WorkingDirectory = _folder });

        // Act
        sut.IO.Open(Caller, 11, file: Encoding.UTF8.GetBytes(name), status: "NEW"u8).ShouldBe(0);
        sut.IO.Close(Caller, 11).ShouldBe(0);

        // Assert
        File.Exists(Path.Combine(_folder, name)).ShouldBeTrue();
        File.Exists(Path.Combine(Environment.CurrentDirectory, name)).ShouldBeFalse();
    }

    [Fact]
    public void InquireFile_WhenTheNameIsNotFull_ShouldLookInTheContextsFolder()
    {
        // Arrange: a file in the context's folder and none of its name
        // where the process is.
        var name = Guid.NewGuid().ToString("N") + ".txt";
        File.WriteAllText(Path.Combine(_folder, name), "there");
        using var sut = CreateContext(new FortranContextOptions { WorkingDirectory = _folder });
        using var elsewhere = CreateContext(new FortranContextOptions());
        int exists;
        int existsElsewhere;

        // Act
        sut.IO.InquireFile(Caller, Encoding.UTF8.GetBytes(name), exist: &exists).ShouldBe(0);
        elsewhere.IO.InquireFile(Caller, Encoding.UTF8.GetBytes(name), exist: &existsElsewhere).ShouldBe(0);

        // Assert
        exists.ShouldNotBe(0);
        existsElsewhere.ShouldBe(0);
    }

    [Fact]
    public void Open_WhenARuleIsOfAFolderFromTheRoot_ShouldTakeANameByTheContextsFolder()
    {
        // Arrange: a rule that lets the files of the context's folder only
        // be read, and a name given without the folder.
        var name = Guid.NewGuid().ToString("N") + ".txt";
        File.WriteAllText(Path.Combine(_folder, name), "there");
        var io = TestFortran.CreateIO(new FortranIOOptions
        {
            DefaultProvider = nameof(DiskFileProvider),
            Rules = [new FortranFileRule { Path = Path.Combine(_folder, "**"), Access = FortranFileAccess.Read }],
        });
        using var sut = new FortranContext(new FortranContextOptions { WorkingDirectory = _folder }, FortranClock.System, FortranHeap.Native, io);

        // Act
        var status = sut.IO.Open(Caller, 11, file: Encoding.UTF8.GetBytes(name), status: "REPLACE"u8);

        // Assert
        status.ShouldNotBe(0);
        File.ReadAllText(Path.Combine(_folder, name)).ShouldBe("there");
    }

    private static FortranContext CreateContext(FortranContextOptions options) =>
        new(options, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }));
}
