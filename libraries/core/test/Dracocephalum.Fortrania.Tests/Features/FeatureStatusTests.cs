using Dracocephalum.Fortrania.Translation;
using Shouldly;

namespace Dracocephalum.Fortrania.Tests.Features;

/// <summary>
/// Holds <c>FEATURES.md</c> against the translator. Each row of the
/// document that names a probe, a small program that uses one feature of
/// the language, has the probe translated: one that the document says is
/// built is to translate, and one it says is not is to be refused. So a
/// feature that is built, or lost, fails here until the document says so.
/// </summary>
public sealed class FeatureStatusTests : IDisposable
{
    // What the translator says of a function it does not know, which it
    // takes for a procedure of another unit: such a probe is not built.
    private const string UnknownProcedure = "which no source of the translation defines";

    // How the note of a row begins whose probe translates and is refused
    // only as the program runs.
    private const string RefusedWhenRun = "Translates;";

    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Features");
    private readonly string _root = Path.Combine(AppContext.BaseDirectory, "features-" + Guid.NewGuid().ToString("N"));

    public FeatureStatusTests() => Directory.CreateDirectory(Path.Combine(_root, "core"));

    /// <summary>Gets each row of the document that names a probe: the probe, the status and the note.</summary>
    public static TheoryData<string, string, string> Rows
    {
        get
        {
            var rows = new TheoryData<string, string, string>();
            foreach (var cells in ReadRows())
            {
                rows.Add(cells.Probe, cells.Status, cells.Note);
            }

            return rows;
        }
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [MemberData(nameof(Rows))]
    public void Translate_WhenARowNamesAProbe_ShouldAgreeWithTheStatusTheRowGives(string probe, string status, string note)
    {
        // Arrange
        var file = Directory.GetFiles(Path.Combine(Folder, "Probes"), probe + ".*").ShouldHaveSingleItem();
        File.Copy(file, Path.Combine(_root, "core", "main" + Path.GetExtension(file)));
        var isBuilt = status is "done" or "in part" || note.StartsWith(RefusedWhenRun, StringComparison.Ordinal);

        // Act
        var result = Translator.Run(
            [
                new TranslationProject
                {
                    Name = "Probe",
                    Settings =
                    [
                        new TranslationOptions
                        {
                            Folder = _root,
                            Output = "out",
                            Sources = [new TranslationOptions.SourceOptions { Name = "Core", Files = [new TranslationOptions.FileOptions { Paths = ["core/*"] }] }],
                        },
                    ],
                    Summary = Path.Combine(_root, "out", ProjectSummary.GetFileName("Probe")),
                },
            ],
            new TranslationRunOptions());

        // Assert
        var translates = result.Succeeded && !result.Messages.Any(message => message.Text.Contains(UnknownProcedure, StringComparison.Ordinal));
        translates.ShouldBe(isBuilt, $"FEATURES.md says {status} of {probe}: {string.Join(" | ", result.Messages.Select(message => message.Text))}");
    }

    [Fact]
    public void Rows_ShouldNameEveryProbeOnceAndGiveAKnownStatus()
    {
        // Arrange
        var probes = Directory.GetFiles(Path.Combine(Folder, "Probes")).Select(Path.GetFileNameWithoutExtension).Order(StringComparer.Ordinal);

        // Act
        var rows = ReadRows();

        // Assert
        rows.Select(row => row.Probe).Order(StringComparer.Ordinal).ShouldBe(probes);
        rows.ShouldAllBe(row => row.Status == "done" || row.Status == "in part" || row.Status == "not yet");
    }

    // The rows of the tables of features that name a probe: a feature, a
    // status, the probe between backticks and a note.
    private static List<(string Probe, string Status, string Note)> ReadRows()
    {
        var rows = new List<(string Probe, string Status, string Note)>();
        foreach (var line in File.ReadLines(Path.Combine(Folder, "FEATURES.md")))
        {
            var cells = line.Split(" | ");
            if (cells is [_, var status, ['`', .. var probe, '`'], var note] && line.StartsWith("| ", StringComparison.Ordinal))
            {
                rows.Add((probe, status, note.TrimEnd('|', ' ')));
            }
        }

        return rows;
    }
}
