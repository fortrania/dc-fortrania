// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Fortrania.Runtime;

/// <summary>
/// Asks the operating system which file an open file or a name is, and
/// gives what it says only where that can be relied on: every name of a
/// file is then one <see cref="FortranFileIdentity"/>, a link's among
/// them. Where the system does not say, or is not to be relied on, it
/// gives nothing, and the caller knows the file by its name.
/// </summary>
/// <remarks>
/// It is the one place that calls <see cref="Interop"/>, and is safe for
/// several threads. The rules by which an answer is relied on are in
/// <c>docs/design/files.md</c>.
/// </remarks>
internal static unsafe class SystemFileIdentity
{
    // The file systems of Linux relied on, by the number the system knows
    // each kind by: those kept on a disk or in memory, and the one of
    // layers a container's files are on. One kept by a program can say
    // anything, and one on another machine says what its mount was told
    // to, so neither is here.
    private const ulong Ext = 0xEF53;
    private const ulong Xfs = 0x58465342;
    private const ulong Btrfs = 0x9123683E;
    private const ulong Zfs = 0x2FC12FC1;
    private const ulong Tmpfs = 0x01021994;
    private const ulong Overlay = 0x794C7630;

    // A file system the machine has itself and not another machine's, in
    // the flags macOS and FreeBSD give of one.
    private const ulong LocalFileSystem = 0x1000;

    // The protocol of a share of Windows, as Windows names it where it
    // says by what a file on another machine is reached.
    private const uint SmbProtocol = 0x00020000;

    // Whether each volume met is relied on, on the systems where finding
    // out is a call of its own that may cost many times an opening. A
    // volume that goes and whose number another is given keeps what the
    // first was found to be until the process ends.
    private static readonly ConcurrentDictionary<ulong, bool> Volumes = new();

    // Set where a system's library has not the call: it is not looked for
    // again.
    private static volatile bool _isMissing;

    /// <summary>Asks which file an open file is.</summary>
    /// <param name="handle">The open file.</param>
    /// <param name="name">The name it was opened by, kept to be shown.</param>
    /// <param name="identity">What the system knows the file by, where it is relied on.</param>
    /// <returns>Whether the system said, and is relied on.</returns>
    public static bool TryRead(SafeFileHandle handle, string name, out FortranFileIdentity identity)
    {
        identity = default;
        if (_isMissing)
        {
            return false;
        }

        try
        {
            if (OperatingSystem.IsWindows())
            {
                return TryReadOnWindows(handle, name, out identity);
            }

            // The handle is kept from being closed by another thread for
            // as long as its number is in use here.
            var isHeld = false;
            try
            {
                handle.DangerousAddRef(ref isHeld);
                return TryReadOnUnix((int)handle.DangerousGetHandle(), name, isOpen: true, out identity, out _);
            }
            finally
            {
                if (isHeld)
                {
                    handle.DangerousRelease();
                }
            }
        }
        catch (Exception exception) when (exception is EntryPointNotFoundException or DllNotFoundException)
        {
            _isMissing = true;
            return false;
        }
    }

    /// <summary>Asks which file a name stands for, with no file opened by the caller.</summary>
    /// <param name="fullName">The full name of the file, which follows a link to what it leads to.</param>
    /// <param name="identity">What the system knows the file by, where it is relied on.</param>
    /// <param name="presence">Whether anything has the name, where the system said, which saves asking it by a call of its own.</param>
    /// <returns>Whether the file is there, the system said which it is, and is relied on.</returns>
    public static bool TryRead(string fullName, out FortranFileIdentity identity, out FilePresence presence)
    {
        identity = default;
        presence = FilePresence.Unknown;
        if (_isMissing)
        {
            return false;
        }

        try
        {
            if (!OperatingSystem.IsWindows())
            {
                return TryReadOnUnix(0, fullName, isOpen: false, out identity, out presence);
            }

            // Windows says what a file is only of one that is open: it is
            // opened for nothing but the asking, which takes no part in
            // who may read and write it. A name too long for the system's
            // own call is not opened, and the file is known by its name.
            using var handle = Interop.Kernel32.CreateFileW(fullName, Interop.Kernel32.NoAccess, Interop.Kernel32.ShareEveryone, 0, Interop.Kernel32.OpenExisting, Interop.Kernel32.BackupSemantics, 0);
            if (handle.IsInvalid)
            {
                presence = Marshal.GetLastPInvokeError() is Interop.Kernel32.FileNotFound or Interop.Kernel32.PathNotFound ? FilePresence.Absent : FilePresence.Unknown;
                return false;
            }

            // It was opened, so it is there, whatever the system is
            // relied on for.
            presence = FilePresence.Present;
            return TryReadOnWindows(handle, fullName, out identity);
        }
        catch (Exception exception) when (exception is EntryPointNotFoundException or DllNotFoundException)
        {
            _isMissing = true;
            return false;
        }
    }

    // Whether a file system of Linux is relied on, by the number of its
    // kind.
    internal static bool IsReliedOnByLinuxKind(ulong kind) => kind is Ext or Xfs or Btrfs or Zfs or Tmpfs or Overlay;

    // Whether a file system of macOS or FreeBSD is relied on: the
    // machine's own, and not of the kind that has no links and makes a
    // file's number up while the file is open, FAT and exFAT.
    internal static bool IsReliedOnByFlagsAndKind(ulong flags, ReadOnlySpan<byte> kindName) =>
        (flags & LocalFileSystem) != 0 && !kindName.StartsWith("msdos"u8) && !kindName.SequenceEqual("exfat"u8);

    // Whether Windows is relied on for a file it gave the long number of,
    // which it gives of none on FAT or exFAT: any on the machine itself,
    // and one on another machine where the share speaks SMB 3 or later.
    internal static bool IsReliedOnByProtocol(bool isRemote, uint protocol, int majorVersion) =>
        !isRemote || (protocol == SmbProtocol && majorVersion >= 3);

    [SupportedOSPlatform("windows")]
    private static bool TryReadOnWindows(SafeFileHandle handle, string name, out FortranFileIdentity identity)
    {
        identity = default;
        Interop.Kernel32.FileIdInformation id;
        if (Interop.Kernel32.GetFileInformationByHandleEx(handle, Interop.Kernel32.FileIdInfo, &id, (uint)sizeof(Interop.Kernel32.FileIdInformation)) == 0
            || (id.FileIdLow | id.FileIdHigh) == 0)
        {
            return false;
        }

        // Asked of every file and not once for a volume: a share shows the
        // serial number of the volume behind it, so the number does not
        // tell a volume here from the same one reached over the network.
        // The call fails for a file on the machine itself, and goes to no
        // other machine for one that is not.
        Interop.Kernel32.FileRemoteProtocolInformation remote = default;
        var isRemote = Interop.Kernel32.GetFileInformationByHandleEx(handle, Interop.Kernel32.FileRemoteProtocolInfo, &remote, (uint)sizeof(Interop.Kernel32.FileRemoteProtocolInformation)) != 0;
        if (!IsReliedOnByProtocol(isRemote, remote.Protocol, remote.ProtocolMajorVersion))
        {
            return false;
        }

        identity = new FortranFileIdentity(name, id.VolumeSerialNumber, new UInt128(id.FileIdHigh, id.FileIdLow));
        return true;
    }

    // Of an open file by its descriptor, or of a name where none is open;
    // with whether anything has the name, which the call says whether or
    // not the system is relied on for which file it is.
    [UnsupportedOSPlatform("windows")]
    private static bool TryReadOnUnix(int descriptor, string name, bool isOpen, out FortranFileIdentity identity, out FilePresence presence)
    {
        identity = default;
        presence = FilePresence.Unknown;
        var buffer = stackalloc byte[Interop.Libc.BufferSize];
        ulong volume;
        ulong number;
        if (OperatingSystem.IsLinux())
        {
            var result = isOpen
                ? Interop.Libc.Statx(descriptor, string.Empty, Interop.Libc.Linux.EmptyPath, Interop.Libc.Linux.BasicStats, buffer)
                : Interop.Libc.Statx(Interop.Libc.Linux.WorkingDirectory, name, 0, Interop.Libc.Linux.BasicStats, buffer);
            if (result != 0)
            {
                presence = ToPresence(isOpen);
                return false;
            }

            volume = ((ulong)*(uint*)(buffer + Interop.Libc.Linux.DeviceMajor) << 32) | *(uint*)(buffer + Interop.Libc.Linux.DeviceMinor);
            number = *(ulong*)(buffer + Interop.Libc.Linux.FileNumber);
        }
        else if (OperatingSystem.IsMacOS())
        {
            if (ReadStatus(descriptor, name, isOpen, buffer) != 0)
            {
                presence = ToPresence(isOpen);
                return false;
            }

            volume = *(uint*)(buffer + Interop.Libc.MacOS.Device);
            number = *(ulong*)(buffer + Interop.Libc.MacOS.FileNumber);
        }
        else if (OperatingSystem.IsFreeBSD())
        {
            if (ReadStatus(descriptor, name, isOpen, buffer) != 0)
            {
                presence = ToPresence(isOpen);
                return false;
            }

            volume = *(ulong*)(buffer + Interop.Libc.FreeBSD.Device);
            number = *(ulong*)(buffer + Interop.Libc.FreeBSD.FileNumber);
        }
        else
        {
            return false;
        }

        presence = FilePresence.Present;

        // No file has the number zero: it is what a file system says that
        // has none to give.
        if (number == 0)
        {
            return false;
        }

        if (!Volumes.TryGetValue(volume, out var isReliedOn))
        {
            isReliedOn = IsVolumeReliedOn(descriptor, name, isOpen, buffer);
            Volumes.TryAdd(volume, isReliedOn);
        }

        if (!isReliedOn)
        {
            return false;
        }

        identity = new FortranFileIdentity(name, volume, number);
        return true;
    }

    // What a call that failed says of the name it was asked of: that
    // nothing has it, or nothing that can be gone by.
    [UnsupportedOSPlatform("windows")]
    private static FilePresence ToPresence(bool isOpen) =>
        !isOpen && Marshal.GetLastPInvokeError() is Interop.Libc.NoSuchFile or Interop.Libc.NotAFolder ? FilePresence.Absent : FilePresence.Unknown;

    // What macOS and FreeBSD say of a file, in the form with its number
    // in 64 bits.
    [UnsupportedOSPlatform("windows")]
    private static int ReadStatus(int descriptor, string name, bool isOpen, byte* buffer)
    {
        if (OperatingSystem.IsMacOS() && RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            return isOpen ? Interop.Libc.FStatWithLongNumbers(descriptor, buffer) : Interop.Libc.StatWithLongNumbers(name, buffer);
        }

        return isOpen ? Interop.Libc.FStat(descriptor, buffer) : Interop.Libc.Stat(name, buffer);
    }

    // Asks what kind of file system the file is on, once for its volume.
    [UnsupportedOSPlatform("windows")]
    private static bool IsVolumeReliedOn(int descriptor, string name, bool isOpen, byte* buffer)
    {
        new Span<byte>(buffer, Interop.Libc.BufferSize).Clear();
        var isLongForm = OperatingSystem.IsMacOS() && RuntimeInformation.ProcessArchitecture == Architecture.X64;
        var result = (isOpen, isLongForm) switch
        {
            (true, true) => Interop.Libc.FStatFsWithLongNumbers(descriptor, buffer),
            (true, false) => Interop.Libc.FStatFs(descriptor, buffer),
            (false, true) => Interop.Libc.StatFsWithLongNumbers(name, buffer),
            (false, false) => Interop.Libc.StatFs(name, buffer),
        };
        if (result != 0)
        {
            return false;
        }

        if (OperatingSystem.IsLinux())
        {
            // A word of the processor's, but for s390x, which has it in
            // 32 bits whatever the word.
            var kind = buffer + Interop.Libc.Linux.FileSystemKind;
            return IsReliedOnByLinuxKind(RuntimeInformation.ProcessArchitecture == Architecture.S390x ? *(uint*)kind : *(nuint*)kind);
        }

        return OperatingSystem.IsMacOS()
            ? IsReliedOnByFlagsAndKind(*(uint*)(buffer + Interop.Libc.MacOS.FileSystemFlags), MemoryMarshal.CreateReadOnlySpanFromNullTerminated(buffer + Interop.Libc.MacOS.FileSystemKindName))
            : IsReliedOnByFlagsAndKind(*(ulong*)(buffer + Interop.Libc.FreeBSD.FileSystemFlags), MemoryMarshal.CreateReadOnlySpanFromNullTerminated(buffer + Interop.Libc.FreeBSD.FileSystemKindName));
    }
}
