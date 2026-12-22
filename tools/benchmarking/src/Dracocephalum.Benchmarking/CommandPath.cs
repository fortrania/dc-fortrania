namespace Dracocephalum.Benchmarking;

/// <summary>Where a command of a suite's file is found.</summary>
internal static class CommandPath
{
    /// <summary>
    /// Gives a command as the system is to be asked for it: a name alone
    /// is left for the system to find on its path, and a path is taken
    /// from the suite's folder, as every other path of the file is. The
    /// system would take it from the driver's own folder.
    /// </summary>
    /// <param name="command">The command as the suite's file has it.</param>
    /// <param name="folder">The suite's folder.</param>
    /// <returns>The name, or the full path.</returns>
    public static string Resolve(string command, string folder) =>
        command.Contains(Path.DirectorySeparatorChar, StringComparison.Ordinal) || command.Contains(Path.AltDirectorySeparatorChar, StringComparison.Ordinal)
            ? Path.GetFullPath(command, folder)
            : command;
}
