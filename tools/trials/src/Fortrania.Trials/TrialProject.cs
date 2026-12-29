using System.Collections.Concurrent;
using System.Reflection;
using System.Reflection.Emit;

namespace Fortrania.Trials;

/// <summary>
/// Projects for a trial to register regions by: an assembly made in
/// memory for each name. A context knows a project by the assembly of a
/// library's class, and a trial of several projects is one assembly.
/// </summary>
internal static class TrialProject
{
    private static readonly ConcurrentDictionary<string, Lazy<Assembly>> Assemblies = new(StringComparer.Ordinal);

    /// <summary>Gives the assembly that stands for the project of a name, the same each time.</summary>
    public static Assembly Get(string name) =>
        Assemblies.GetOrAdd(
            name,
            static name => new Lazy<Assembly>(() => AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.Run))).Value;
}
