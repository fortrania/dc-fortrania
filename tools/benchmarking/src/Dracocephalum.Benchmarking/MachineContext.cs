using System.Runtime.InteropServices;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// What a run says of the machine it was taken on: its processor and
/// its system, and nothing that names the machine or whoever uses it,
/// so that a run's file may be shown as it is.
/// </summary>
/// <param name="Processor">The processor, as the system names it.</param>
/// <param name="Architecture">The architecture the driver ran on.</param>
/// <param name="Cores">How many processors the system counts.</param>
/// <param name="System">The system and its version.</param>
internal sealed record MachineContext(string Processor, string Architecture, int Cores, string System)
{
    /// <summary>Reads the machine the driver is running on.</summary>
    /// <returns>What a run says of it.</returns>
    public static MachineContext Read() =>
        new(ReadProcessor(), RuntimeInformation.ProcessArchitecture.ToString(), Environment.ProcessorCount, RuntimeInformation.OSDescription.Trim());

    private static string ReadProcessor()
    {
        try
        {
            if (OperatingSystem.IsLinux() && File.Exists("/proc/cpuinfo"))
            {
                foreach (var line in File.ReadLines("/proc/cpuinfo"))
                {
                    if (line.StartsWith("model name", StringComparison.Ordinal) && line.IndexOf(':', StringComparison.Ordinal) is > 0 and var colon)
                    {
                        return line[(colon + 1)..].Trim();
                    }
                }
            }
        }
        catch (IOException)
        {
            // What the system does not say is not said.
        }

        // Windows gives the family and model here; elsewhere nothing does
        // without a program run for it.
        return Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "unknown";
    }
}
