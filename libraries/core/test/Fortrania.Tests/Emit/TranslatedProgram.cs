using System.Reflection;
using System.Runtime.Loader;
using Fortrania.Analysis;
using Fortrania.Emit;
using Fortrania.Runtime;
using Fortrania.Syntax;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Fortrania.Tests.Emit;

/// <summary>
/// FORTRAN source taken the whole way: translated, compiled together with a
/// C# class that calls it, and loaded, so that a test can run it.
/// </summary>
internal sealed class TranslatedProgram
{
    public const string Namespace = "Translated";

    public const string ClassName = "Library";

    private static readonly IReadOnlyList<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path)),
        MetadataReference.CreateFromFile(typeof(Fortran).Assembly.Location),
    ];

    // The assemblies of the program, each project's before those that
    // call into it.
    private readonly IReadOnlyList<Assembly> _assemblies;

    private TranslatedProgram(IReadOnlyList<Assembly> assemblies) => _assemblies = assemblies;

    /// <summary>Translates every program unit of <paramref name="fortran"/>, one C# file each.</summary>
    public static IReadOnlyList<string> Translate(string fortran, EmitOptions? options = null) => Translate(fortran, options, null);

    // The same, with the common blocks the units name added to a list,
    // which the class is then written with.
    private static List<string> Translate(string fortran, EmitOptions? options, List<EmittedCommonBlock>? commonBlocks)
    {
        using var reader = new StringReader(fortran);
        var tables = SourceParser.Parse(FixedFormReader.Read(reader)).Units
            .Select(unit => SymbolTableBuilder.Build(unit, _ => null))
            .ToList();

        var catalogue = new ProcedureCatalogue();
        var summaries = new List<UnitSummary>();
        foreach (var table in tables)
        {
            TypeChecker.Check(table);
            summaries.Add(UnitSummarizer.Summarize(table));
            catalogue.Add(summaries[^1]);
        }

        foreach (var summary in summaries)
        {
            CallChecker.Check(summary, catalogue.Find);
        }

        var emitter = new CSharpEmitter(options ?? new EmitOptions(Namespace, ClassName), catalogue.Find);
        var units = tables.Select(table => emitter.EmitUnit(table)).ToList();
        commonBlocks?.AddRange(CSharpEmitter.GatherCommonBlocks(units));
        return units.Select(unit => unit.Text).ToList();
    }

    /// <summary>
    /// Translates <paramref name="fortran"/> and compiles it with
    /// <paramref name="driver"/>, the members of a static class named
    /// <c>Driver</c> in the same namespace as the translated class.
    /// </summary>
    public static TranslatedProgram Compile(string fortran, string driver, EmitOptions? options = null)
    {
        var commonBlocks = new List<EmittedCommonBlock>();
        var units = Translate(fortran, options, commonBlocks);
        var whole = new CSharpEmitter(options ?? new EmitOptions(Namespace, ClassName), _ => null).EmitClass(null, [], commonBlocks);
        var project = CSharpEmitter.EmitProject(options?.ProjectNamespace ?? options?.Namespace ?? Namespace, [], hasLargeBuffers: false);
        var sources = units.Append(whole).Append(project).Append(
            $$"""
            using System;
            using Fortrania.Runtime;

            namespace {{Namespace}};

            public static unsafe class Driver
            {
            {{driver}}
            }

            // The translated library as a program of its own, which a test
            // can make and dispose in one.
            public sealed class Standalone : {{options?.ClassName ?? ClassName}}, IDisposable
            {
                private readonly FortranContext _own;

                public Standalone()
                    : this(new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()])))
                {
                }

                private Standalone(FortranContext context)
                    : base(context) => _own = context;

                public void Dispose() => _own.Dispose();
            }
            """).ToList();

        return Load(sources);
    }

    /// <summary>
    /// Translates several libraries, each of which may call into those
    /// given before it, each to a class of its name in one namespace, one
    /// C# file per program unit and one per class.
    /// </summary>
    public static IReadOnlyList<string> TranslateLibraries(params (string ClassName, string Fortran)[] libraries)
    {
        var parsed = libraries.Select(library =>
        {
            using var reader = new StringReader(library.Fortran);
            var tables = SourceParser.Parse(FixedFormReader.Read(reader)).Units
                .Select(unit => SymbolTableBuilder.Build(unit, _ => null))
                .ToList();

            var catalogue = new ProcedureCatalogue();
            var summaries = new List<UnitSummary>();
            foreach (var table in tables)
            {
                TypeChecker.Check(table);
                summaries.Add(UnitSummarizer.Summarize(table));
                catalogue.Add(summaries[^1]);
            }

            return (library.ClassName, Tables: tables, Summaries: summaries, Catalogue: catalogue);
        }).ToList();

        // A call is checked against whichever library defines what it calls.
        ProcedureInterface? FindAnywhere(string name) =>
            parsed.Select(library => library.Catalogue.Find(name)).FirstOrDefault(found => found is not null);

        var files = new List<string>();
        foreach (var library in parsed)
        {
            foreach (var summary in library.Summaries)
            {
                CallChecker.Check(summary, FindAnywhere);
            }

            var options = new EmitOptions(Namespace, library.ClassName)
            {
                References =
                [
                    .. parsed
                        .TakeWhile(other => other.ClassName != library.ClassName)
                        .Where(other => library.Summaries.Any(summary => summary.Calls.Any(call =>
                            other.Catalogue.Find(call.Name) is not null
                            || call.Arguments.Any(argument => argument.Name is { } name && other.Catalogue.Find(name) is not null))))
                        .Select(other => new LibraryReference(Namespace, other.ClassName, other.Catalogue.Find)),
                ],
            };

            var emitter = new CSharpEmitter(options, library.Catalogue.Find);
            var units = library.Tables.Select(table => emitter.EmitUnit(table)).ToList();
            files.AddRange(units.Select(unit => unit.Text));
            files.Add(emitter.EmitClass(null, [], CSharpEmitter.GatherCommonBlocks(units)));
        }

        return files;
    }

    /// <summary>
    /// Translates several libraries, each calling into those before it, and compiles
    /// them with <paramref name="driver"/>, the members of a static class
    /// named <c>Driver</c> in their namespace.
    /// </summary>
    public static TranslatedProgram CompileLibraries(string driver, params (string ClassName, string Fortran)[] libraries) =>
        Load(
        [
            .. TranslateLibraries(libraries),
            CSharpEmitter.EmitProject(Namespace, [], hasLargeBuffers: false),
            $$"""
            using System;
            using Fortrania.Runtime;

            namespace {{Namespace}};

            public static unsafe class Driver
            {
            {{driver}}
            }
            """,
        ]);

    /// <summary>Compiles C# sources written elsewhere, a whole translation's among them.</summary>
    public static TranslatedProgram FromSources(IEnumerable<string> sources) => Load([.. sources]);

    /// <summary>
    /// Compiles what a translation wrote under a folder, each project into
    /// an assembly of its own and of its name, as a build does: a context
    /// knows a project by its assembly. A project is a folder that has a
    /// summary; what lies in none, and <paramref name="others"/>, is
    /// compiled last into one assembly that refers to them all.
    /// </summary>
    public static TranslatedProgram FromFolder(string folder, params string[] others)
    {
        var roots = Directory.GetFiles(folder, "*.fortrania-summary.json", SearchOption.AllDirectories)
            .Select(summary => Path.GetDirectoryName(summary)!)
            .Distinct(StringComparer.Ordinal)
            .OrderByDescending(root => root.Length)
            .ToList();
        var projects = roots.ToDictionary(root => root, _ => new List<string>(), StringComparer.Ordinal);
        var rest = new List<string>();
        foreach (var file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var root = roots.FirstOrDefault(root => file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal));
            (root is null ? rest : projects[root]).Add(File.ReadAllText(file));
        }

        rest.AddRange(others);
        var images = new List<(string Name, byte[] Image)>();
        var pending = projects.Where(project => project.Value.Count > 0).Select(project => (Name: Path.GetFileName(project.Key), Sources: project.Value)).ToList();

        // A project compiles once those it calls into have: each turn takes
        // every one that does, and a turn that takes none has found what
        // does not compile at all.
        while (pending.Count > 0)
        {
            var compiled = pending.Select(project => (project, Image: TryCompile(project.Name, project.Sources, images, out _))).Where(one => one.Image is not null).ToList();
            if (compiled.Count == 0)
            {
                TryCompile(pending[0].Name, pending[0].Sources, images, out var errors);
                throw new InvalidOperationException($"The translated code of {pending[0].Name} does not compile:\n{errors}");
            }

            foreach (var (project, image) in compiled)
            {
                images.Add((project.Name, image!));
                pending.Remove(project);
            }
        }

        if (rest.Count > 0)
        {
            var name = "Translated" + Guid.NewGuid().ToString("N");
            images.Add((name, TryCompile(name, rest, images, out var errors)
                ?? throw new InvalidOperationException("The translated code does not compile:\n" + errors + "\n\n" + string.Join("\n\n", rest))));
        }

        // A context of their own, so that two tests may each have a project
        // of one name; a project finds those it calls into among them.
        var context = new AssemblyLoadContext("Translated" + Guid.NewGuid().ToString("N"));
        var loaded = new Dictionary<string, Assembly>(StringComparer.Ordinal);
        context.Resolving += (_, wanted) => wanted.Name is { } name ? loaded.GetValueOrDefault(name) : null;
        foreach (var (name, image) in images)
        {
            loaded[name] = context.LoadFromStream(new MemoryStream(image));
        }

        return new TranslatedProgram([.. images.Select(image => loaded[image.Name])]);
    }

    /// <summary>Calls the <c>Main</c> of a class that takes nothing and gives the program's exit code.</summary>
    public int RunMain(string typeName)
    {
        var main = FindType(typeName).GetMethod("Main", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!;
        return (int)main.Invoke(null, null)!;
    }

    private static TranslatedProgram Load(IReadOnlyList<string> sources)
    {
        var compilation = CSharpCompilation.Create(
            "Translated" + Guid.NewGuid().ToString("N"),
            sources.Select(source => CSharpSyntaxTree.ParseText(source)),
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release, allowUnsafe: true));

        using var image = new MemoryStream();
        var result = compilation.Emit(image);
        if (!result.Success)
        {
            var errors = result.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
            throw new InvalidOperationException(
                "The translated code does not compile:\n" + string.Join('\n', errors) + "\n\n" + string.Join("\n\n", sources));
        }

        image.Position = 0;
        return new TranslatedProgram([AssemblyLoadContext.Default.LoadFromStream(image)]);
    }

    private static byte[]? TryCompile(string name, IReadOnlyList<string> sources, IReadOnlyList<(string Name, byte[] Image)> projects, out string errors)
    {
        var compilation = CSharpCompilation.Create(
            name,
            sources.Select(source => CSharpSyntaxTree.ParseText(source)),
            [.. References, .. projects.Select(project => MetadataReference.CreateFromImage(project.Image))],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release, allowUnsafe: true));

        using var image = new MemoryStream();
        var result = compilation.Emit(image);
        errors = string.Join('\n', result.Diagnostics.Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
        return result.Success ? image.ToArray() : null;
    }

    private Type FindType(string name) =>
        _assemblies.Select(assembly => assembly.GetType(name)).FirstOrDefault(type => type is not null)
            ?? throw new InvalidOperationException($"The program has no type {name}.");

    /// <summary>Calls a static method of the driver that takes no arguments.</summary>
    public T Run<T>(string method)
    {
        var driver = FindType($"{Namespace}.Driver");
        try
        {
            return (T)driver.GetMethod(method)!.Invoke(null, null)!;
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}
