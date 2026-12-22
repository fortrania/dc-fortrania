using System.ComponentModel;
using System.Diagnostics;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// Keeps the driver off the core the contenders are timed on. They are
/// kept to one logical processor of it; the driver, left where the
/// system puts it, may be put on the other, where it shares the core's
/// caches with whatever is being timed.
/// </summary>
internal static class QuietCore
{
    /// <summary>Has the driver run on no processor of a core from now on, where the system allows it and other processors are left.</summary>
    /// <param name="processorsOfCore">The logical processors of the core.</param>
    /// <returns>Whether the driver is kept off them.</returns>
    public static bool TryKeepDriverOff(IReadOnlyList<int> processorsOfCore)
    {
        if (!(OperatingSystem.IsWindows() || OperatingSystem.IsLinux()))
        {
            return false;
        }

        try
        {
            using var driver = Process.GetCurrentProcess();
            var allowed = (long)driver.ProcessorAffinity;
            var left = GetAffinityWithout(allowed, processorsOfCore);
            if (left == 0)
            {
                return false;
            }

            driver.ProcessorAffinity = (nint)left;
            return true;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>Gives the processors a process may run on without those of a core.</summary>
    /// <param name="allowed">The processors it may run on, a bit each.</param>
    /// <param name="processorsOfCore">The logical processors of the core.</param>
    /// <returns>The processors left, a bit each; none where the core's are all it has.</returns>
    internal static long GetAffinityWithout(long allowed, IReadOnlyList<int> processorsOfCore)
    {
        foreach (var processor in processorsOfCore)
        {
            if (processor is >= 0 and < 64)
            {
                allowed &= ~(1L << processor);
            }
        }

        return allowed;
    }
}
