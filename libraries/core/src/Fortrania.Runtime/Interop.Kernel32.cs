// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;

namespace Fortrania.Runtime;

/// <summary>
/// The calls the runtime makes past the platform, to an operating system's
/// own library, each with what that system fills in: one nested class a
/// library. Nothing but <see cref="SystemFileIdentity"/> calls them, and
/// nothing is here that the platform has a call for.
/// </summary>
internal static partial class Interop
{
    /// <summary>The calls of Windows, which says what an open file is and by what protocol it is reached.</summary>
    [SupportedOSPlatform("windows")]
    internal static unsafe partial class Kernel32
    {
        // The classes of what GetFileInformationByHandleEx is asked for.
        public const int FileRemoteProtocolInfo = 13;
        public const int FileIdInfo = 18;

        // An opening that asks for no access, lets everyone else have the
        // file meanwhile, takes only a file that is there, and takes a
        // folder as well as a file.
        public const uint NoAccess = 0;
        public const uint ShareEveryone = 7;
        public const uint OpenExisting = 3;
        public const uint BackupSemantics = 0x02000000;

        // What an opening says went wrong where a name is of no file: no
        // such file, and no such folder on the way to it.
        public const int FileNotFound = 2;
        public const int PathNotFound = 3;

        [LibraryImport("kernel32", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static partial SafeFileHandle CreateFileW(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

        [LibraryImport("kernel32")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        public static partial int GetFileInformationByHandleEx(SafeFileHandle file, int informationClass, void* information, uint size);

        /// <summary>What Windows knows a file by: its volume's serial number and the file's own, of 128 bits, as two halves.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct FileIdInformation
        {
            public ulong VolumeSerialNumber;
            public ulong FileIdLow;
            public ulong FileIdHigh;
        }

        /// <summary>
        /// By what protocol a file on another machine is reached, and its
        /// version: the first fields of what Windows fills in, in a size
        /// that holds all of it, since Windows refuses one that does not.
        /// </summary>
        [StructLayout(LayoutKind.Explicit, Size = 256)]
        public struct FileRemoteProtocolInformation
        {
            [FieldOffset(4)]
            public uint Protocol;

            [FieldOffset(8)]
            public ushort ProtocolMajorVersion;
        }
    }
}
