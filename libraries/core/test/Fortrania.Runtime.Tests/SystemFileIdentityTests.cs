using System.Runtime.InteropServices;
using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// What the operating system says a file is, asked of an open file and of
/// a name, on files in a folder of the tests' own, which every machine
/// the tests run on has on a file system that is relied on; and the rules
/// by which a file system is relied on, which are the same on every
/// machine.
/// </summary>
public sealed partial class SystemFileIdentityTests : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N")));

    public void Dispose() => _folder.Delete(recursive: true);

    [Fact]
    public void TryRead_WhenTwoNamesAreHardLinksToOneFile_ShouldKnowThemAsOneAndAnotherFileAsAnother()
    {
        // Arrange
        var first = Make("first.bin");
        var other = Make("other.bin");
        var link = Path.Combine(_folder.FullName, "link.bin");
        MakeHardLink(link, first);

        // Act
        var isFirstSaid = SystemFileIdentity.TryRead(first, out var sut, out _);
        var isLinkSaid = SystemFileIdentity.TryRead(link, out var linked, out _);
        var isOtherSaid = SystemFileIdentity.TryRead(other, out var another, out _);

        // Assert
        (isFirstSaid, isLinkSaid, isOtherSaid).ShouldBe((true, true, true));
        (sut == linked, sut == another, sut.HasSystemId, linked.Name).ShouldBe((true, false, true, link));
    }

    [Fact]
    public void TryRead_WhenANameIsASymbolicLink_ShouldKnowItAsTheFileItLeadsTo()
    {
        // Arrange: Windows lets only some accounts make one.
        var first = Make("first.bin");
        var link = Path.Combine(_folder.FullName, "link.bin");
        try
        {
            File.CreateSymbolicLink(link, first);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Assert.Skip("This account may not make a symbolic link.");
        }

        // Act
        var isFirstSaid = SystemFileIdentity.TryRead(first, out var sut, out _);
        var isLinkSaid = SystemFileIdentity.TryRead(link, out var linked, out _);
        using var handle = File.OpenHandle(link);
        var isOpenSaid = SystemFileIdentity.TryRead(handle, link, out var opened);

        // Assert
        (isFirstSaid, isLinkSaid, isOpenSaid).ShouldBe((true, true, true));
        (sut == linked, sut == opened).ShouldBe((true, true));
    }

    [Fact]
    public void TryRead_WhenAnOpenFileAndItsNameAreAsked_ShouldSayTheSameOfBoth()
    {
        // Arrange
        var first = Make("first.bin");
        var other = Make("other.bin");
        using var handle = File.OpenHandle(first, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
        using var otherHandle = File.OpenHandle(other);

        // Act: asked again after the file is written, which moves no file
        // to another number.
        var isOpenSaid = SystemFileIdentity.TryRead(handle, first, out var sut);
        RandomAccess.Write(handle, [9], 0);
        var isSaidAgain = SystemFileIdentity.TryRead(handle, first, out var again);
        var isNameSaid = SystemFileIdentity.TryRead(first, out var named, out _);
        var isOtherSaid = SystemFileIdentity.TryRead(otherHandle, other, out var another);

        // Assert
        (isOpenSaid, isSaidAgain, isNameSaid, isOtherSaid).ShouldBe((true, true, true, true));
        (sut == again, sut == named, sut == another).ShouldBe((true, true, false));
    }

    [Fact]
    public void TryRead_WhenNoFileHasTheName_ShouldSayNothing()
    {
        // Arrange
        var missing = Path.Combine(_folder.FullName, "missing.bin");

        // Act
        var isSaid = SystemFileIdentity.TryRead(missing, out var sut, out var ofMissing);
        var isBelowSaid = SystemFileIdentity.TryRead(Path.Combine(missing, "below.bin"), out _, out var ofBelowNoFolder);
        SystemFileIdentity.TryRead(Make("there.bin"), out _, out var ofFile);
        SystemFileIdentity.TryRead(_folder.FullName, out _, out var ofFolder);

        // Assert: nothing has the name, nor one below a folder that is
        // not there; a file is there, and so is a folder.
        (isSaid, sut.HasSystemId, isBelowSaid).ShouldBe((false, false, false));
        (ofMissing, ofBelowNoFolder, ofFile, ofFolder).ShouldBe((FilePresence.Absent, FilePresence.Absent, FilePresence.Present, FilePresence.Present));
    }

    [Theory]
    [InlineData(0xEF53UL, true)] // ext4 and its elders
    [InlineData(0x58465342UL, true)] // XFS
    [InlineData(0x9123683EUL, true)] // Btrfs
    [InlineData(0x2FC12FC1UL, true)] // ZFS
    [InlineData(0x01021994UL, true)] // in memory
    [InlineData(0x794C7630UL, true)] // layers, a container's
    [InlineData(0x65735546UL, false)] // kept by a program
    [InlineData(0x6969UL, false)] // NFS
    [InlineData(0xFE534D42UL, false)] // SMB 2 and later
    [InlineData(0xFF534D42UL, false)] // SMB 1
    [InlineData(0x4D44UL, false)] // FAT
    [InlineData(0x2011BAB0UL, false)] // exFAT
    [InlineData(0x01021997UL, false)] // a drive of Windows seen from its Linux
    [InlineData(0UL, false)]
    public void IsReliedOnByLinuxKind_WhenGivenTheNumberOfAKind_ShouldRelyOnlyOnThoseOfADiskOrMemory(ulong kind, bool expected)
    {
        // Act
        var actual = SystemFileIdentity.IsReliedOnByLinuxKind(kind);

        // Assert
        actual.ShouldBe(expected);
    }

    [Theory]
    [InlineData(0x1000UL, "apfs", true)]
    [InlineData(0x1000UL, "hfs", true)]
    [InlineData(0x10005010UL, "zfs", true)]
    [InlineData(0x1000UL, "ufs", true)]
    [InlineData(0x1000UL, "tmpfs", true)]
    [InlineData(0x1000UL, "msdos", false)]
    [InlineData(0x1000UL, "msdosfs", false)]
    [InlineData(0x1000UL, "exfat", false)]
    [InlineData(0UL, "smbfs", false)]
    [InlineData(0UL, "nfs", false)]
    [InlineData(0UL, "apfs", false)]
    public void IsReliedOnByFlagsAndKind_WhenGivenWhatTheSystemSaysOfAFileSystem_ShouldRelyOnTheMachinesOwnThatHasLinks(ulong flags, string kind, bool expected)
    {
        // Act
        var actual = SystemFileIdentity.IsReliedOnByFlagsAndKind(flags, System.Text.Encoding.ASCII.GetBytes(kind));

        // Assert
        actual.ShouldBe(expected);
    }

    [Theory]
    [InlineData(false, 0u, 0, true)]
    [InlineData(true, 0x00020000u, 3, true)]
    [InlineData(true, 0x00020000u, 4, true)]
    [InlineData(true, 0x00020000u, 2, false)]
    [InlineData(true, 0x00020000u, 1, false)]
    [InlineData(true, 0x00250000u, 4, false)] // NFS, as Windows numbers it
    [InlineData(true, 0u, 3, false)]
    public void IsReliedOnByProtocol_WhenAFileIsOnAnotherMachine_ShouldRelyOnlyOnAShareOfVersionThreeOrLater(bool isRemote, uint protocol, int majorVersion, bool expected)
    {
        // Act
        var actual = SystemFileIdentity.IsReliedOnByProtocol(isRemote, protocol, majorVersion);

        // Assert
        actual.ShouldBe(expected);
    }

    // The platform makes no hard link, so the system is asked to.
    private static void MakeHardLink(string link, string target)
    {
        var isMade = OperatingSystem.IsWindows() ? CreateHardLinkW(link, target, 0) != 0 : Link(target, link) == 0;
        isMade.ShouldBeTrue();
    }

    [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int CreateHardLinkW(string link, string target, nint security);

    [LibraryImport("libc", EntryPoint = "link", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Link(string target, string link);

    private string Make(string name)
    {
        var path = Path.Combine(_folder.FullName, name);
        File.WriteAllBytes(path, [1, 2, 3]);
        return path;
    }
}
