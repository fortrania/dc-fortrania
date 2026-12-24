using Shouldly;

namespace Fortrania.Build.Tests;

/// <summary>
/// The package's targets with a project of plugins: it is built before
/// the library that refers to it, takes part in the translation, and
/// has the library translated again when it changes.
/// </summary>
public sealed class BuildTargetsPluginTests : BuildTargetsTestBase
{
    [Fact]
    public async Task Build_WhenALibraryReferencesAProjectOfPlugins_ShouldBuildItFirstAndTranslateAgainWhenItChanges()
    {
        // Arrange: a project of one plugin, which marks every file, and the
        // library referring to it as plugins are referred to.
        Put("Plugin/Example.Plugin.csproj", """
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <Nullable>enable</Nullable>
                <EnableDynamicLoading>true</EnableDynamicLoading>
              </PropertyGroup>
              <ItemGroup>
                <Reference Include="../package/tools/net10.0/Fortrania.dll" Private="false" />
              </ItemGroup>
            </Project>
            """);
        Put("Plugin/Marker.cs", Marker("first"));
        Put("Lib/Example.Lib.csproj", ProjectFile("""<ItemGroup><ProjectReference Include="../Plugin/Example.Plugin.csproj" ReferenceOutputAssembly="false" OutputItemType="FortraniaPlugin" /></ItemGroup>"""));

        // Act
        var (code, output) = await BuildAsync();
        Put("Plugin/Marker.cs", Marker("second"));
        var changed = await BuildAsync();

        // Assert: the plugin took part, and the library does not refer to
        // its assembly.
        code.ShouldBe(0, output);
        output.ShouldNotContain(": warning", Case.Sensitive);
        changed.Code.ShouldBe(0, changed.Output);
        File.ReadAllText(Path.Combine(Root, "Lib/Generated/Core/TWICE.g.cs")).ShouldEndWith("// Marked second.\n");
        File.Exists(Path.Combine(Root, "Lib/bin/Debug/net10.0/Example.Plugin.dll")).ShouldBeFalse();
        (await RunAsync("dotnet", Path.Combine(Root, "App/bin/Debug/net10.0/Example.App.dll"))).Code.ShouldBe(9 + 2 + 2);
    }

    // A plugin that ends every file with a line of the word given.
    private static string Marker(string word) =>
        $$"""
        namespace Example.Plugin;

        public sealed class Marker : Fortrania.Plugins.ITranslationPlugin
        {
            public void BeforeWrite(Fortrania.Plugins.TranslationContext context)
            {
                foreach (var file in context.GeneratedFiles)
                {
                    file.Text += "// Marked {{word}}.\n";
                }
            }
        }
        """;
}
