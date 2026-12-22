using System.Buffers.Binary;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// Which of a machine's logical processors are the threads of one core,
/// as the system says. What is timed is kept to one of them, and the
/// others of its core share its caches and its ports: a neighbour busy
/// there slowed a copy two to three times on the machine measured.
/// </summary>
internal static partial class CoreTopology
{
    // What the system is asked for: the logical processors of each core.
    private const int RelationProcessorCore = 0;

    /// <summary>Gives the logical processors that share a core with one of them.</summary>
    /// <param name="processor">A logical processor, counted from none.</param>
    /// <returns>The logical processors of its core, itself among them; itself alone where the system does not say.</returns>
    public static IReadOnlyList<int> GetProcessorsOfCore(int processor)
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return ReadWindows(processor) ?? [processor];
            }

            if (OperatingSystem.IsLinux())
            {
                var file = string.Create(CultureInfo.InvariantCulture, $"/sys/devices/system/cpu/cpu{processor}/topology/thread_siblings_list");
                return File.Exists(file) ? ParseList(File.ReadAllText(file)) ?? [processor] : [processor];
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // What the system does not say is taken as a core of one thread.
        }

        return [processor];
    }

    /// <summary>Reads a list of logical processors as Linux writes one: numbers and ranges, with commas between.</summary>
    /// <param name="text">The list, <c>2-3</c> or <c>2,10</c>.</param>
    /// <returns>The processors, or <see langword="null"/> where the text is no such list.</returns>
    internal static IReadOnlyList<int>? ParseList(string text)
    {
        var processors = new List<int>();
        foreach (var part in text.Trim().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var ends = part.Split('-');
            if (ends.Length is < 1 or > 2
                || !int.TryParse(ends[0], NumberStyles.None, CultureInfo.InvariantCulture, out var first)
                || !int.TryParse(ends[^1], NumberStyles.None, CultureInfo.InvariantCulture, out var last)
                || last < first)
            {
                return null;
            }

            processors.AddRange(Enumerable.Range(first, last - first + 1));
        }

        return processors.Count == 0 ? null : processors;
    }

    /// <summary>Reads the processors of a core from what Windows gives of every core.</summary>
    /// <param name="records">The records as the system writes them, one a core after another.</param>
    /// <param name="processor">A logical processor of the first group, counted from none.</param>
    /// <returns>The logical processors of its core, or <see langword="null"/> where no record has it.</returns>
    internal static IReadOnlyList<int>? FindInWindowsRecords(ReadOnlySpan<byte> records, int processor)
    {
        // A record: what it is of, its length, then for a core a byte of
        // flags, another, twenty kept back, how many groups, and for
        // each group its processors as bits and its number.
        const int MaskOffset = 32;
        const int GroupOffset = 40;
        while (records.Length >= GroupOffset + 2)
        {
            var length = BinaryPrimitives.ReadInt32LittleEndian(records[4..]);
            if (length <= 0 || length > records.Length)
            {
                return null;
            }

            var mask = BinaryPrimitives.ReadUInt64LittleEndian(records[MaskOffset..]);
            var group = BinaryPrimitives.ReadUInt16LittleEndian(records[GroupOffset..]);
            if (BinaryPrimitives.ReadInt32LittleEndian(records) == RelationProcessorCore && group == 0 && processor < 64 && (mask & (1UL << processor)) != 0)
            {
                return [.. Enumerable.Range(0, 64).Where(bit => (mask & (1UL << bit)) != 0)];
            }

            records = records[length..];
        }

        return null;
    }

    private static IReadOnlyList<int>? ReadWindows(int processor)
    {
        var length = 0;
        GetLogicalProcessorInformationEx(RelationProcessorCore, [], ref length);
        if (length <= 0)
        {
            return null;
        }

        var records = new byte[length];
        return GetLogicalProcessorInformationEx(RelationProcessorCore, records, ref length) ? FindInWindowsRecords(records.AsSpan(0, length), processor) : null;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetLogicalProcessorInformationEx(int relationship, [Out] byte[] buffer, ref int length);
}
