// Says where a character constant of translated code lies: the page of
// memory that Fortran.AddrOf gives an address in, as the system's map of
// the process has it, and whether a store there would be let through. On
// Linux only, which has the map in /proc/self/maps.
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// The address taken as Fortran.AddrOf takes it, written out here so that
// the probe builds for .NET 8 too, which the runtime does not.
nuint address;
unsafe
{
    address = (nuint)Unsafe.AsPointer(ref MemoryMarshal.GetReference("A CHARACTER CONSTANT"u8));
}

Console.WriteLine($"runtime: {RuntimeInformation.FrameworkDescription}, {(Type.GetType("Mono.RuntimeStructs") is null ? "CoreCLR" : "Mono")}");
Console.WriteLine($"machine: {RuntimeInformation.ProcessArchitecture}, {(BitConverter.IsLittleEndian ? "little" : "big")}-endian");
Console.WriteLine($"constant: 0x{address:x}");

const string Map = "/proc/self/maps";
if (!File.Exists(Map))
{
    Console.WriteLine($"page: unknown, the system has no {Map}");
    return 2;
}

// Each line is "start-end permissions offset device inode path", the
// addresses in hexadecimal and the path left out where nothing is mapped
// from a file.
foreach (var line in File.ReadLines(Map))
{
    var fields = line.Split(' ', 6, StringSplitOptions.RemoveEmptyEntries);
    var range = fields[0].Split('-');
    var start = ulong.Parse(range[0], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    var end = ulong.Parse(range[1], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
    if (address >= start && address < end)
    {
        var permissions = fields[1];
        var path = fields.Length > 5 ? fields[5].Trim() : "(not mapped from a file)";
        Console.WriteLine($"page: {line}");
        Console.WriteLine($"mapped from: {path}");
        Console.WriteLine($"a store there: {(permissions[1] == 'w' ? "is let through, and changes the constant" : "stops the process")}");
        return 0;
    }
}

Console.WriteLine("page: not in the map");
return 1;
