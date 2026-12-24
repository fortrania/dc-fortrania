using System.Diagnostics;

namespace Fortrania.Build.Tests;

/// <summary>
/// What the tests of the package's targets build: a library made of two
/// settings files and a program, each project with settings files of its
/// own, the library's translation kept in its folder and the program's in
/// its intermediate folder, built with <c>dotnet build</c> as someone who
/// references the package builds them.
/// </summary>
/// <remarks>
/// The package is laid out as it is packed, the command beside the targets,
/// and the projects import the props and the targets where a package's are
/// imported: after the SDK's props, and after its targets. The folder the
/// projects lie in holds empty files of the names MSBuild looks upward for,
/// so that nothing of this repository's own build reaches them. The SDK is
/// what runs the tests, so it is no live dependency of theirs.
/// <para>
/// Each test lays the projects out in a folder of its own, so the tests
/// are in several classes for the runner to take side by side: a build
/// takes ten seconds and more, and one class after another waited four
/// minutes and a half for them.
/// </para>
/// </remarks>
public abstract class BuildTargetsTestBase : IDisposable
{
    // What a build's output says, at normal verbosity, where it runs the
    // compiler: the compiler's command line.
    protected const string CompilerRuns = "/noconfig";

    // A build that has not ended by then is not going to.
    private static readonly TimeSpan BuildTimeout = TimeSpan.FromMinutes(5);

    private const string Library =
        """
              SUBROUTINE APPLY ( F, X, Y )
              DOUBLE PRECISION F, X, Y
              EXTERNAL F
              Y = F ( X )
              END

              DOUBLE PRECISION FUNCTION TWICE ( X )
              DOUBLE PRECISION X
              TWICE = 2 * X
              END
        """;

    // The program, which a test may change before it builds.
    protected const string Program =
        """
              PROGRAM TOOL
              DOUBLE PRECISION Y, SQUARE, TWICE, HALF
              EXTERNAL SQUARE
              CALL APPLY ( SQUARE, 3.0D0, Y )
              CALL EXIT ( INT ( Y + TWICE ( 1.0D0 ) + HALF ( 4.0D0 ) ) )
              END

              DOUBLE PRECISION FUNCTION SQUARE ( X )
              DOUBLE PRECISION X
              SQUARE = X * X
              END
        """;

    // The library's second translation, written to its intermediate folder
    // and compiled into the same assembly.
    private const string Half =
        """
              DOUBLE PRECISION FUNCTION HALF ( X )
              DOUBLE PRECISION X
              HALF = X / 2
              END
        """;

    private const string Main =
        """
        using Fortrania.Runtime;

        using var context = new FortranContext(FortranContextOptions.Standalone, FortranClock.System, FortranHeap.Native, new FortranIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider) }, FortranHeap.Native, [new DiskFileProvider()]));
        try
        {
            context.GetOrCreate<Example.App.AppMain>().TOOL();
            return 0;
        }
        catch (FortranStopException stop)
        {
            return stop.ExitCode;
        }

        """;

    protected BuildTargetsTestBase()
    {
        LayOutPackage();
        foreach (var name in new[] { "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props" })
        {
            Put(name, "<Project />");
        }

        Put("Lib/Example.Lib.csproj", ProjectFile(string.Empty));
        Put("Lib/lib.fortrania.json", """{ "output": ".", "sources": [ { "name": "Core", "files": [ { "paths": [ "fortran/*.f" ] } ] } ] }""");
        Put("Lib/fortran/lib.f", Library);
        Put("Lib/more.fortrania.json", """{ "output": "more", "sources": [ { "name": "Halves", "files": [ { "paths": [ "more/*.f" ] } ] } ] }""");
        Put("Lib/more/half.f", Half);

        Put("App/Example.App.csproj", ProjectFile("""<PropertyGroup><OutputType>Exe</OutputType></PropertyGroup><ItemGroup><ProjectReference Include="../Lib/Example.Lib.csproj" /></ItemGroup>"""));
        Put("App/app.fortrania.json", """{ "output": "$(IntermediateOutput)/fortrania", "sources": [ { "name": "AppMain", "files": [ { "paths": [ "fortran/*.f" ] } ] } ] }""");
        Put("App/fortran/main.f", Program);
        Put("App/Program.cs", Main);
    }

    /// <summary>Gets the folder the projects of this test lie in.</summary>
    protected string Root { get; } = Path.Combine(AppContext.BaseDirectory, "build-" + Guid.NewGuid().ToString("N"));

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(isDisposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Takes away the folder the projects were laid out in.</summary>
    /// <param name="isDisposing">Whether it is asked for, and not left to the collector.</param>
    protected virtual void Dispose(bool isDisposing)
    {
        if (isDisposing && Directory.Exists(Root))
        {
            Directory.Delete(Root, recursive: true);
        }
    }

    protected static string ProjectFile(string body) =>
        $"""
        <Project>
          <Import Project="Sdk.props" Sdk="Microsoft.NET.Sdk" />
          <Import Project="../package/build/Fortrania.Build.props" />
          <PropertyGroup>
            <TargetFramework>net10.0</TargetFramework>
            <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
            <Nullable>enable</Nullable>
          </PropertyGroup>
          <ItemGroup>
            <Reference Include="../package/lib/Fortrania.Runtime.dll" />
          </ItemGroup>
          {body}
          <Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk" />
          <Import Project="../package/build/Fortrania.Build.targets" />
        </Project>
        """;

    // Builds the program, and with it the library, as a person would; its
    // outcome and what it said. No build node is left to be reused, so that
    // nothing of a build is left running but the compiler's server, as
    // after any build.
    protected Task<(int Code, string Output)> BuildAsync(params string[] properties) =>
        RunAsync("dotnet", ["build", Path.Combine(Root, "App/Example.App.csproj"), "-nodeReuse:false", "-v:n", .. properties]);

    protected static async Task<(int Code, string Output)> RunAsync(string program, params string[] arguments)
    {
        var start = new ProcessStartInfo(program) { RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        // What the test's own build left in the environment would steer
        // the build started here to another SDK's pieces.
        foreach (var name in start.Environment.Keys.Where(key => key.StartsWith("MSBuild", StringComparison.OrdinalIgnoreCase)).ToList())
        {
            start.Environment.Remove(name);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{program} did not start.");
        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(BuildTimeout);
        await process.WaitForExitAsync(timeout.Token);
        return (process.ExitCode, await output + await error);
    }

    // The package as it is packed: the command under tools, and the
    // props and targets under build; the runtime beside them, for the
    // projects.
    private void LayOutPackage()
    {
        var tools = Path.Combine(Root, "package/tools/net10.0");
        var lib = Path.Combine(Root, "package/lib");
        Directory.CreateDirectory(tools);
        Directory.CreateDirectory(lib);
        foreach (var name in new[] { "Fortrania.Cli.dll", "Fortrania.Cli.runtimeconfig.json", "Fortrania.dll" })
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, name), Path.Combine(tools, name));
        }

        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fortrania.Runtime.dll"), Path.Combine(lib, "Fortrania.Runtime.dll"));

        // And the kernel's assembly beside it, which a restore of the runtime's package brings from a package of its own.
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Dracocephalum.Numerics.dll"), Path.Combine(lib, "Dracocephalum.Numerics.dll"));
        Directory.CreateDirectory(Path.Combine(Root, "package/build"));
        foreach (var name in new[] { "Fortrania.Build.props", "Fortrania.Build.targets" })
        {
            File.Copy(Path.Combine(AppContext.BaseDirectory, "package/build", name), Path.Combine(Root, "package/build", name));
        }
    }

    protected void Put(string path, string text)
    {
        var full = Path.Combine(Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full) ?? Root);
        File.WriteAllText(full, text);
    }
}
