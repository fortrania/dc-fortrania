using Dracocephalum.Fortrania.Translation;
using Shouldly;

namespace Dracocephalum.Fortrania.Tests.Features;

/// <summary>
/// Holds <c>FEATURES.md</c> against the translator. Each row of the
/// document that names a probe, a small program that uses one feature of
/// the language, has the probe translated: one that the document says is
/// built is to translate, and one it says is not is to be refused. So a
/// feature that is built, or lost, fails here until the document says so.
/// The numbers that are made of the rows, in the document and in the
/// <c>README.md</c>, and the names of variances the rows give, are held
/// against what they are taken from as well.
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
            foreach (var row in ReadRows().Where(row => row.Probe.Length > 0))
            {
                rows.Add(row.Probe, row.Status, row.Note);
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
        rows.Select(row => row.Probe).Where(probe => probe.Length > 0).Order(StringComparer.Ordinal).ShouldBe(probes);
        rows.ShouldAllBe(row => row.Status == "done" || row.Status == "in part" || row.Status == "not yet");
    }

    [Fact]
    public void Counts_ShouldBeWhatTheRowsOfEachStandardCome_InTheDocumentAndInTheReadme()
    {
        // Arrange
        var counted = ReadRows()
            .GroupBy(row => row.Standard, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => (Done: group.Count(row => row.Status == "done"), Part: group.Count(row => row.Status == "in part"), Not: group.Count(row => row.Status == "not yet"), All: group.Count()),
                StringComparer.Ordinal);

        // Act: the table of the document, a standard and four numbers, and
        // that of the README, a standard and so many of so many.
        var said = ReadCells("FEATURES.md", 5)
            .Where(cells => counted.ContainsKey(cells[0]))
            .ToDictionary(cells => cells[0], cells => string.Join(' ', cells[1..]), StringComparer.Ordinal);
        var summarized = ReadCells("README.md", 3)
            .Where(cells => counted.ContainsKey(cells[0]))
            .ToDictionary(cells => cells[0], cells => cells[1], StringComparer.Ordinal);

        // Assert
        said.ShouldBe(counted.ToDictionary(pair => pair.Key, pair => $"{pair.Value.Done} {pair.Value.Part} {pair.Value.Not} {pair.Value.All}", StringComparer.Ordinal), ignoreOrder: true);
        summarized.ShouldBe(counted.ToDictionary(pair => pair.Key, pair => $"{pair.Value.Done} of {pair.Value.All}", StringComparer.Ordinal), ignoreOrder: true);
    }

    [Fact]
    public void Notes_WhenTheyNameAVariance_ShouldNameOneTheVariancesHave()
    {
        // Arrange: the names of the variances, each the first cell of its row.
        var names = ReadCells("VARIANCES.md", 5).Select(cells => cells[0]).Where(cell => cell is ['`', .., '`']).ToHashSet(StringComparer.Ordinal);

        // Act: what a note names after it says that a feature differs.
        const string Marker = "Differs in a corner: ";
        var cited = ReadRows()
            .Where(row => row.Note.Contains(Marker, StringComparison.Ordinal))
            .SelectMany(row => row.Note[(row.Note.IndexOf(Marker, StringComparison.Ordinal) + Marker.Length)..].Split(", in [")[0].Split(", "))
            .ToList();

        // Assert
        names.Count.ShouldBeGreaterThan(0);
        cited.ShouldNotBeEmpty();
        cited.ShouldAllBe(name => names.Contains(name));
    }

    // The rows of the tables of features, each with the standard it
    // stands under: a feature, a status, the probe between backticks or
    // nothing, and a note.
    private static List<(string Standard, string Probe, string Status, string Note)> ReadRows()
    {
        var rows = new List<(string Standard, string Probe, string Status, string Note)>();
        var standard = string.Empty;
        foreach (var line in File.ReadLines(Path.Combine(Folder, "FEATURES.md")))
        {
            if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                standard = line[3..];
            }
            else if (ToCells(line) is [_, var status and ("done" or "in part" or "not yet"), var probe, var note])
            {
                rows.Add((standard, probe.Trim('`'), status, note));
            }
        }

        return rows;
    }

    // The rows of a document that have so many cells, each as its cells.
    private static List<string[]> ReadCells(string document, int count) =>
        [.. File.ReadLines(Path.Combine(Folder, document)).Select(ToCells).Where(cells => cells.Length == count)];

    // The cells of a row of a table, or none for a line that is no row.
    private static string[] ToCells(string line) => line.StartsWith("| ", StringComparison.Ordinal) && line.EndsWith('|')
        ? [.. line[1..^1].Split(" | ").Select(cell => cell.Trim())]
        : [];
}
