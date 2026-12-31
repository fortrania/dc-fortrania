// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Fortrania.Runtime;

/// <content>The calls of the C library of Linux, macOS and FreeBSD.</content>
internal static partial class Interop
{
    /// <summary>
    /// The calls of a system's C library that say what a file is and what
    /// kind of file system it is on, and where in what each fills in the
    /// answers are: the calls are one for all three systems, and what they
    /// fill in is each system's own.
    /// </summary>
    [UnsupportedOSPlatform("windows")]
    internal static unsafe partial class Libc
    {
        // What the calls say went wrong where a name is of no file: no
        // such file, and a part of the path that is no folder. The same
        // numbers on all three systems.
        public const int NoSuchFile = 2;
        public const int NotAFolder = 20;

        // More than any of the systems fills in for any of the calls: the
        // largest is FreeBSD's account of a file system, of 2,344 bytes.
        public const int BufferSize = 4096;

        [LibraryImport("libc", EntryPoint = "statx", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        public static partial int Statx(int directory, string path, int flags, uint mask, byte* buffer);

        [LibraryImport("libc", EntryPoint = "fstat")]
        public static partial int FStat(int descriptor, byte* buffer);

        [LibraryImport("libc", EntryPoint = "stat", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        public static partial int Stat(string path, byte* buffer);

        [LibraryImport("libc", EntryPoint = "fstatfs")]
        public static partial int FStatFs(int descriptor, byte* buffer);

        [LibraryImport("libc", EntryPoint = "statfs", StringMarshalling = StringMarshalling.Utf8)]
        public static partial int StatFs(string path, byte* buffer);

        // macOS on x64 has two forms of each of these, of which the plain
        // name is the older, with a file's number in 32 bits: the form
        // with 64 has a name of its own there, and is the only one on
        // Arm64, under the plain name.
        [LibraryImport("libc", EntryPoint = "fstat$INODE64")]
        public static partial int FStatWithLongNumbers(int descriptor, byte* buffer);

        [LibraryImport("libc", EntryPoint = "stat$INODE64", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        public static partial int StatWithLongNumbers(string path, byte* buffer);

        [LibraryImport("libc", EntryPoint = "fstatfs$INODE64")]
        public static partial int FStatFsWithLongNumbers(int descriptor, byte* buffer);

        [LibraryImport("libc", EntryPoint = "statfs$INODE64", StringMarshalling = StringMarshalling.Utf8)]
        public static partial int StatFsWithLongNumbers(string path, byte* buffer);

        /// <summary>Where Linux has its answers, in what <c>statx</c> fills in, which is one layout on every processor, and in what <c>statfs</c> does.</summary>
        public static class Linux
        {
            // Asked of an open file: the file itself, named by no path.
            public const int EmptyPath = 0x1000;

            // Asked of a path: taken from the working directory where it
            // is not full, which the runtime's always are.
            public const int WorkingDirectory = -100;

            // What is asked for: what the older calls give, the file's
            // number among it.
            public const uint BasicStats = 0x7FF;

            public const int FileNumber = 32;
            public const int DeviceMajor = 136;
            public const int DeviceMinor = 140;

            // A word of the processor's, first in what statfs fills in.
            public const int FileSystemKind = 0;
        }

        /// <summary>Where macOS has its answers, in the forms with a file's number in 64 bits.</summary>
        public static class MacOS
        {
            public const int Device = 0;
            public const int FileNumber = 8;
            public const int FileSystemFlags = 64;
            public const int FileSystemKindName = 72;
        }

        /// <summary>Where FreeBSD has its answers, from its release 12 on.</summary>
        public static class FreeBSD
        {
            public const int Device = 0;
            public const int FileNumber = 8;
            public const int FileSystemFlags = 8;
            public const int FileSystemKindName = 280;
        }
    }
}
