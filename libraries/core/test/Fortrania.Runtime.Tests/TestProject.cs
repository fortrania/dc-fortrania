using System.Collections.Concurrent;
using System.Reflection;
using System.Reflection.Emit;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Projects for a test to register and declare by: an assembly made in
/// memory for each name, and classes in it to stand for its libraries. A
/// context knows a project by the assembly of a library's class, and a
/// test of several projects has one assembly of its own.
/// </summary>
internal static class TestProject
{
    private static readonly ConcurrentDictionary<string, Lazy<ModuleBuilder>> Modules = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<(string Project, string Library), Lazy<Type>> Libraries = new();

    /// <summary>Gives the assembly that stands for the project of a name, the same each time.</summary>
    public static Assembly Get(string name) => GetLibrary(name, "Marker").Assembly;

    /// <summary>Gives the class that stands for a library of a project, the same each time.</summary>
    public static Type GetLibrary(string project, string library) =>
        Libraries.GetOrAdd(
            (project, library),
            static key => new Lazy<Type>(() => GetModule(key.Project).DefineType(key.Library, TypeAttributes.Public | TypeAttributes.Class).CreateType())).Value;

    private static ModuleBuilder GetModule(string name) =>
        Modules.GetOrAdd(
            name,
            static name => new Lazy<ModuleBuilder>(() => AssemblyBuilder.DefineDynamicAssembly(new AssemblyName(name), AssemblyBuilderAccess.Run).DefineDynamicModule(name))).Value;
}
