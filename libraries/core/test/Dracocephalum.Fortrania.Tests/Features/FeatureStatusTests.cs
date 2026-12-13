using System.Globalization;
using System.Text;
using Dracocephalum.Fortrania.Tests.Documents;
using Dracocephalum.Fortrania.Translation;
using Shouldly;

namespace Dracocephalum.Fortrania.Tests.Features;

/// <summary>
/// Holds <c>FEATURES.md</c> against the translator. A row of that
/// document is a file in <c>Features/Probes</c>: a small program that
/// uses one feature of the language, headed by comment lines that say the
/// row, or such lines alone for a row that has no program. Each program is
/// translated: one its heading says is built is to translate, and one it
/// says is not is to be refused. The tables of the document, and the
/// numbers of the <c>README.md</c>, are to be what those headings come to.
/// </summary>
/// <remarks>
/// The tables are written from the headings, not by hand: a run with the
/// environment variable <c>FORTRANIA_WRITE_FEATURES</c> set to 1 writes
/// them into the document, and any other run fails where they differ.
/// </remarks>
public sealed class FeatureStatusTests : IDisposable
{
    // What the translator says of a function it does not know, which it
    // takes for a procedure of another unit: such a probe is not built.
    private const string UnknownProcedure = "which no source of the translation defines";

    // How the note of a row begins whose probe translates and is refused
    // only as the program runs.
    private const string RefusedWhenRun = "Translates;";

    // The line that heads the table of counts, and the headings between
    // which the tables of the standards stand.
    private const string CountsHead = "| Standard | Done | In part | Not yet | Rows |";
    private const string AfterStandards = "## Beside the language";

    private static readonly string[] Standards =
    [
        "FORTRAN 66 and before", "FORTRAN 77", "Extensions to FORTRAN 77 in wide use", "Fortran 90", "Fortran 95",
        "Fortran 2003", "Fortran 2008", "Fortran 2018", "Fortran 2023",
    ];

    private static readonly string Probes = RepositoryDocuments.GetPath("libraries/core/test/Dracocephalum.Fortrania.Tests/Features/Probes");
    private readonly string _root = Path.Combine(AppContext.BaseDirectory, "features-" + Guid.NewGuid().ToString("N"));

    public FeatureStatusTests() => Directory.CreateDirectory(Path.Combine(_root, "core"));

    /// <summary>Gets each row that has a probe, by its name.</summary>
    public static TheoryData<string> RowsWithAProbe
    {
        get
        {
            var rows = new TheoryData<string>();
            foreach (var row in ReadRows().Where(row => row.File is not null))
            {
                rows.Add(row.Name);
            }

            return rows;
        }
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Theory]
    [MemberData(nameof(RowsWithAProbe))]
    public void Translate_WhenARowHasAProbe_ShouldAgreeWithTheStatusTheRowGives(string name)
    {
        // Arrange
        var row = ReadRows().Single(row => row.Name == name);
        var file = row.File.ShouldNotBeNull();
        File.Copy(file, Path.Combine(_root, "core", "main" + Path.GetExtension(file)));
        var isBuilt = row.Status is "done" or "in part" || row.Note.StartsWith(RefusedWhenRun, StringComparison.Ordinal);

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
        translates.ShouldBe(isBuilt, $"{name} is headed {row.Status}: {string.Join(" | ", result.Messages.Select(message => message.Text))}");
    }

    [Fact]
    public void Rows_ShouldEachSayAStandardAnAreaAndAStatusThatAreKnown()
    {
        // Act
        var rows = ReadRows();

        // Assert
        rows.ShouldNotBeEmpty();
        rows.ShouldAllBe(row => Standards.Contains(row.Standard) && row.Area.Length > 0 && row.Feature.Length > 0);
        rows.ShouldAllBe(row => row.Status == "done" || row.Status == "in part" || row.Status == "not yet");
        rows.Select(row => row.Order).ShouldBeUnique();
    }

    [Fact]
    public void Document_ShouldHaveTheTablesTheRowsCome_AndTheReadmeTheirNumbers()
    {
        // Arrange
        var rows = ReadRows();
        var path = RepositoryDocuments.GetPath("FEATURES.md");
        var document = File.ReadAllText(path);
        var ending = document.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var text = document.ReplaceLineEndings("\n");

        // Act: the document with its two written parts as the rows make
        // them, and the numbers the README is to say.
        var written = Replace(Replace(text, CountsHead, "\n\n", WriteCounts(rows)), "## " + Standards[0], AfterStandards, WriteStandards(rows));
        if (Environment.GetEnvironmentVariable("FORTRANIA_WRITE_FEATURES") == "1")
        {
            File.WriteAllText(path, written.ReplaceLineEndings(ending));
        }

        var summarized = File.ReadLines(RepositoryDocuments.GetPath("README.md"))
            .Select(line => line.Split(" | "))
            .Where(cells => cells.Length == 3 && Standards.Contains(cells[0][2..]))
            .ToDictionary(cells => cells[0][2..], cells => cells[1], StringComparer.Ordinal);

        // Assert
        text.ShouldBe(written, "FEATURES.md is not what the headings of the probes come to; a run with FORTRANIA_WRITE_FEATURES=1 writes it");
        summarized.ShouldBe(
            Standards.ToDictionary(standard => standard, standard => $"{Count(rows, standard, "done")} of {rows.Count(row => row.Standard == standard)}", StringComparer.Ordinal),
            ignoreOrder: true);
    }

    // The rows of the table of counts, a standard to a line.
    private static string WriteCounts(List<FeatureRow> rows)
    {
        var text = new StringBuilder(CountsHead).Append("\n|---|---|---|---|---|\n");
        foreach (var standard in Standards)
        {
            text.Append(CultureInfo.InvariantCulture, $"| {standard} | {Count(rows, standard, "done")} | {Count(rows, standard, "in part")} | {Count(rows, standard, "not yet")} | {rows.Count(row => row.Standard == standard)} |\n");
        }

        return text.ToString();
    }

    // A section for each standard, and under it a table for each area in
    // the order of its first row.
    private static string WriteStandards(List<FeatureRow> rows)
    {
        var text = new StringBuilder();
        foreach (var standard in Standards)
        {
            text.Append(CultureInfo.InvariantCulture, $"## {standard}\n");
            foreach (var area in rows.Where(row => row.Standard == standard).GroupBy(row => row.Area, StringComparer.Ordinal).OrderBy(area => area.Min(row => row.Order)))
            {
                text.Append(CultureInfo.InvariantCulture, $"\n### {standard}: {area.Key}\n\n| Feature | Status | Probe | Note |\n|---|---|---|---|\n");
                foreach (var row in area.OrderBy(row => row.Order))
                {
                    var differs = row.Variances.Count == 0
                        ? string.Empty
                        : $"Differs in a corner: {string.Join(", ", row.Variances.Select(variance => $"[`{variance}`](VARIANCES.md#{variance})"))}.";
                    var note = string.Join(' ', new[] { row.Note, differs }.Where(part => part.Length > 0));
                    text.Append(CultureInfo.InvariantCulture, $"| {row.Feature} | {row.Status} | {(row.File is null ? string.Empty : $"`{row.Name}`")} | {note} |\n");
                }
            }

            text.Append('\n');
        }

        return text.ToString();
    }

    private static int Count(List<FeatureRow> rows, string standard, string status) => rows.Count(row => row.Standard == standard && row.Status == status);

    // A text with what stands from one marker up to another replaced.
    private static string Replace(string text, string from, string upTo, string replacement)
    {
        var start = text.IndexOf(from, StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0);
        var end = text.IndexOf(upTo, start, StringComparison.Ordinal);
        end.ShouldBeGreaterThan(start);
        return string.Concat(text.AsSpan(0, start), replacement.TrimEnd('\n'), upTo.StartsWith('\n') ? string.Empty : "\n\n", text.AsSpan(end));
    }

    // The rows, each from the comment lines that head its file: a key, a
    // colon and what it says, after the mark of a comment and a greater
    // sign.
    private static List<FeatureRow> ReadRows()
    {
        var rows = new List<FeatureRow>();
        foreach (var file in Directory.GetFiles(Probes).Order(StringComparer.Ordinal))
        {
            var said = File.ReadLines(file)
                .TakeWhile(line => line.Length > 2 && line[1] == '>')
                .Select(line => line[2..].Split(':', 2))
                .ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim(), StringComparer.Ordinal);
            rows.Add(new FeatureRow(
                Path.GetFileNameWithoutExtension(file),
                Path.GetExtension(file) == ".txt" ? null : file,
                said["feature"],
                said["standard"],
                said["area"],
                said["status"],
                int.Parse(said["order"], CultureInfo.InvariantCulture),
                said.GetValueOrDefault("note", string.Empty),
                said.TryGetValue("variances", out var variances) ? [.. variances.Split(", ")] : []));
        }

        return rows;
    }
}
