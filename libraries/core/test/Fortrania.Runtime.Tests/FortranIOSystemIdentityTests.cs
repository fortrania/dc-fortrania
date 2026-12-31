using System.Runtime.InteropServices;
using System.Text;
using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// A file of the disk's known by what the operating system knows it by:
/// two names for one file are one file to an <c>INQUIRE</c> and to the
/// buffer, a file an <c>OPEN</c> makes is the same file to the next
/// <c>OPEN</c> of its name, and with the setting off a file is known by
/// its name as before.
/// </summary>
public sealed unsafe partial class FortranIOSystemIdentityTests : IDisposable
{
    private const int RecordLength = 64;

    private readonly DirectoryInfo _folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N")));

    public void Dispose() => _folder.Delete(recursive: true);

    [Theory]
    [InlineData(true, 1, 11)]
    [InlineData(false, 0, -1)]
    public void InquireFile_WhenTheFileIsOpenByAnotherNameOfIt_ShouldFindItOpenOnlyWhereTheSystemIsAsked(bool useSystemFileIdentity, int expectedOpened, int expectedNumber)
    {
        // Arrange: a file and a hard link to it.
        var (first, link) = MakeLinked();
        using var io = TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider), UseSystemFileIdentity = useSystemFileIdentity });
        using var sut = new FortranIOContext(io);
        Open(sut, 11, first, "OLD");

        // Act
        var opened = -2;
        var number = -2;
        sut.InquireFile(Caller, Encoding.UTF8.GetBytes(link), opened: &opened, number: &number).ShouldBe(0);

        // Assert
        (opened, number).ShouldBe((expectedOpened, expectedNumber));
    }

    [Fact]
    public void Read_WhenAnotherUnitWroteTheRecordThroughAnotherNameOfTheFile_ShouldGiveItBeforeItReachesTheFile()
    {
        // Arrange
        var (first, link) = MakeLinked();
        using var io = TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) });
        using var sut = new FortranIOContext(io);
        Open(sut, 11, first, "OLD");
        Open(sut, 12, link, "OLD");

        // Act
        Write(sut, 11, record: 3, value: 42);
        var read = Read(sut, 12, record: 3);
        var reached = new FileInfo(first).Length;

        // Assert: one buffer for the file, which both units have.
        (read, reached).ShouldBe((42, 3));
    }

    [Fact]
    public void Open_WhenTheFileIsMadeByOneUnitAndOpenedAgainByItsName_ShouldBeOneFileToBoth()
    {
        // Arrange: no file yet, so that the first OPEN makes it and had
        // no file to ask of by name.
        var path = Path.Combine(_folder.FullName, "made.bin");
        using var io = TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) });
        using var sut = new FortranIOContext(io);
        Open(sut, 11, path, "NEW");
        Open(sut, 12, path, "OLD");

        // Act
        Write(sut, 11, record: 2, value: 7);
        var read = Read(sut, 12, record: 2);
        var opened = -2;
        var number = -2;
        sut.InquireFile(Caller, Encoding.UTF8.GetBytes(path), opened: &opened, number: &number).ShouldBe(0);

        // Assert
        (read, opened, new FileInfo(path).Length).ShouldBe((7, 1, 0));
        number.ShouldBeOneOf(11, 12);
    }

    [Fact]
    public void Open_WhenTheFileIsToBeReplacedAndAnotherUnitLetsNobodyElseHaveIt_ShouldRefuseAndLeaveTheFileAsItIs()
    {
        // Arrange
        var (first, link) = MakeLinked();
        using var io = TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider), Share = FortranFileShare.None });
        using var sut = new FortranIOContext(io);
        Open(sut, 11, first, "OLD");

        // Act: by the file's other name, which only the system knows to
        // be the same file.
        var status = sut.Open(Caller, 12, file: Encoding.UTF8.GetBytes(link), status: "REPLACE"u8, access: "DIRECT"u8, recl: RecordLength);

        // Assert
        status.ShouldNotBe(0);
        new FileInfo(first).Length.ShouldBe(3);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void InquireFile_WhenAUnitIsConnectedAndTheSystemSaysWhichFileANameIs_ShouldNotAskAgainWhetherTheFileIsThere(bool isThere, int expectedExist)
    {
        // Arrange: a unit on one file, so that the file asked of is held
        // against it, and a provider that counts what it is asked.
        var (first, _) = MakeLinked();
        var asked = Path.Combine(_folder.FullName, "asked.bin");
        if (isThere)
        {
            File.WriteAllBytes(asked, [1]);
        }

        var provider = new CountingProvider(new DiskFileProvider());
        using var io = TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(CountingProvider) }, providers: [provider]);
        using var sut = new FortranIOContext(io);
        Open(sut, 11, first, "OLD");
        var before = provider.AskedWhetherThere;

        // Act
        var exist = -2;
        var opened = -2;
        sut.InquireFile(Caller, Encoding.UTF8.GetBytes(asked), exist: &exist, opened: &opened).ShouldBe(0);

        // Assert
        (exist, opened, provider.AskedWhetherThere - before).ShouldBe((expectedExist, 0, 0));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void InquireFile_WhenTheNameIsAFolders_ShouldSayItIsThereHoweverItIsAsked(bool useSystemFileIdentity, bool isAUnitConnected)
    {
        // Arrange: with a unit connected the system is asked which file
        // the name is, and with none the provider is asked whether it is
        // there; the two are to say the same, which is what the
        // reference compiler says.
        var (first, _) = MakeLinked();
        using var io = TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider), UseSystemFileIdentity = useSystemFileIdentity });
        using var sut = new FortranIOContext(io);
        if (isAUnitConnected)
        {
            Open(sut, 11, first, "OLD");
        }

        // Act
        var exist = -2;
        var opened = -2;
        sut.InquireFile(Caller, Encoding.UTF8.GetBytes(_folder.FullName), exist: &exist, opened: &opened).ShouldBe(0);

        // Assert
        (exist, opened).ShouldBe((1, 0));
    }

    [Fact]
    public void Open_WhenTheFileWasFoundMissingAndIsThenMade_ShouldBeThereToTheNextThatAsks()
    {
        // Arrange: a unit connected already, so that the OPEN asks which
        // file the name is before any file has it.
        var (first, _) = MakeLinked();
        var made = Path.Combine(_folder.FullName, "made.bin");
        using var io = TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) });
        using var sut = new FortranIOContext(io);
        Open(sut, 11, first, "OLD");
        Open(sut, 11, made, "NEW");

        // Act
        var exist = -2;
        var number = -2;
        sut.InquireFile(Caller, Encoding.UTF8.GetBytes(made), exist: &exist, number: &number).ShouldBe(0);

        // Assert
        (exist, number).ShouldBe((1, 11));
    }

    // A provider that counts how many times it is asked whether a file
    // is there.
    private sealed class CountingProvider(IFortranFileProvider inner) : DelegatingFortranFileProvider(inner)
    {
        public int AskedWhetherThere { get; private set; }

        public override bool Exists(in FortranFileRequest request)
        {
            AskedWhetherThere++;
            return base.Exists(in request);
        }
    }

    // A file of three bytes and a hard link to it, which the platform has
    // no call to make, so the system is asked to.
    private (string First, string Link) MakeLinked()
    {
        var first = Path.Combine(_folder.FullName, "first.bin");
        var link = Path.Combine(_folder.FullName, "link.bin");
        File.WriteAllBytes(first, [1, 2, 3]);
        var isMade = OperatingSystem.IsWindows() ? CreateHardLinkW(link, first, 0) != 0 : Link(first, link) == 0;
        isMade.ShouldBeTrue();
        return (first, link);
    }

    private static void Open(FortranIOContext context, int unit, string path, string status) =>
        context.Open(Caller, unit, file: Encoding.UTF8.GetBytes(path), status: Encoding.ASCII.GetBytes(status), access: "DIRECT"u8, recl: RecordLength).ShouldBe(0);

    private static void Write(FortranIOContext context, int unit, int record, long value)
    {
        var writer = context.BeginUnformattedWrite(Caller, unit, record);
        writer.Write(&value, 8, 8);
        writer.End().ShouldBe(0);
    }

    private static long Read(FortranIOContext context, int unit, int record)
    {
        long value = -1;
        var reader = context.BeginUnformattedRead(Caller, unit, record);
        reader.Read(&value, 8, 8);
        reader.End().ShouldBe(0);
        return value;
    }

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int CreateHardLinkW(string link, string target, nint security);

    [LibraryImport("libc", EntryPoint = "link", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Link(string target, string link);
}
