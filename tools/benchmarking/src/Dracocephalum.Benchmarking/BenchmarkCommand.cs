using System.Globalization;

namespace Dracocephalum.Benchmarking;

/// <summary>
/// The command line of the driver: reads what it is asked, and runs it.
/// It ends with zero where every contender gave a time of every case,
/// one where something failed, and two where it was asked what it cannot
/// follow.
/// </summary>
internal static class BenchmarkCommand
{
    /// <summary>What the driver ends with where every contender gave a time of every case.</summary>
    public const int Completed = 0;

    /// <summary>What it ends with where a contender failed a case, or the run could not be taken.</summary>
    public const int Failed = 1;

    /// <summary>What it ends with where the command line is not one it follows.</summary>
    public const int Misused = 2;

    private const string Usage =
        """
        Sets programs against each other, in turn, and says how each stands to one of them.

          benchmark run <suite's file> [--preset <name>] [--sets <names>] [--reference <name>]
                        [--contenders <names>] [--cases <text>] [--rounds <number>]
                        [--minimum-milliseconds <number>] [--settle-within <part>]
                        [--results <folder>] [--order-seed <number>] [--build always|never]
                        [--core <number>|any] [--time-limit <seconds>] [--case-timeout <seconds>]

        run takes a suite: it builds and starts each contender's shim, has every one
        take each case once a round in an order drawn afresh, and gives each one's
        time over the reference's, round by round. The reference is run a second time
        against itself, which says how small a difference the run can tell.

        Whatever is not given is the suite's file's and the preset's.

          --preset                the way the run is taken, the suite's own unless given
          --sets                  the sets to take, by name with commas between
          --reference             the contender every other's time is given against,
                                  the suite's own unless given
          --contenders            the contenders to take beside the reference
          --cases                 the text a case's name is to hold: 'double/8x' say
          --rounds                the most rounds
          --minimum-milliseconds  how long a contender repeats a case each time
          --settle-within         the part of their median a case's ratios may range
                                  over for it to be taken no further; 0 takes every round
          --results               the folder the run is written to
          --order-seed            what the order of the contenders is drawn from
          --build                 whether the shims are built first, always unless given
          --core                  the processor every contender is kept to, counted from
                                  none, or any for wherever the system puts each
          --time-limit            how many seconds the run may take before it starts no
                                  further case; what it has by then is written as any run
          --case-timeout          how many seconds a contender may take over one case
                                  beyond what it repeats it for, 300 unless given

          benchmark compare <earlier run's file> <later run's file> [--contenders <names>]
                            [--cases <text>] [--beyond <part>]

        compare holds a run against one that was kept. Times are never held against
        times, since a machine runs twice as fast one hour as another: it is each
        contender's time over the reference's, within its own run, that the two runs
        are compared by. A change is told where the rounds of the two lie apart and
        their middles differ by the part given; and whether each contender gave the
        bits it gave before is said whatever the times.

          --contenders            the contenders to look at, every one of both unless given
          --cases                 the text a case's name is to hold
          --beyond                the part of its time a change is to be at the least
                                  to be told, 0.1 unless given
        """;

    private static readonly string[] CompareOptionNames = ["--contenders", "--cases", "--beyond"];

    private static readonly string[] RunOptionNames =
    [
        "--preset", "--sets", "--reference", "--contenders", "--cases", "--rounds", "--minimum-milliseconds", "--settle-within", "--results", "--order-seed", "--build", "--core", "--time-limit", "--case-timeout",
    ];

    /// <summary>Runs what a command line asks.</summary>
    /// <param name="arguments">The command line.</param>
    /// <param name="output">Where what is found is written.</param>
    /// <param name="error">Where what went wrong is written.</param>
    /// <param name="workingDirectory">The folder a path that is not full is taken from.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <param name="cancellationToken">Stops the run.</param>
    /// <returns><see cref="Completed"/>, <see cref="Failed"/> or <see cref="Misused"/>.</returns>
    public static async Task<int> RunAsync(
        IReadOnlyList<string> arguments,
        TextWriter output,
        TextWriter error,
        string workingDirectory,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (arguments.Count == 0 || arguments[0] is "--help" or "-h")
        {
            await output.WriteLineAsync(Usage).ConfigureAwait(false);
            return arguments.Count == 0 ? Misused : Completed;
        }

        if (arguments[0] == "compare")
        {
            if (TryReadCompareOptions(arguments, workingDirectory, out var wrong) is not { } toCompare)
            {
                await error.WriteLineAsync(wrong).ConfigureAwait(false);
                return Misused;
            }

            try
            {
                await RunComparing.RunAsync(toCompare, output, cancellationToken).ConfigureAwait(false);
                return Completed;
            }
            catch (BenchmarkException exception)
            {
                await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
                return Failed;
            }
        }

        if (arguments[0] != "run")
        {
            await error.WriteLineAsync($"'{arguments[0]}' is not a command; the commands are run and compare.").ConfigureAwait(false);
            return Misused;
        }

        if (TryReadRunOptions(arguments, workingDirectory, out var mistake) is not { } options)
        {
            await error.WriteLineAsync(mistake).ConfigureAwait(false);
            return Misused;
        }

        try
        {
            return await SuiteRun.RunAsync(options, null, output, timeProvider, cancellationToken).ConfigureAwait(false) ? Completed : Failed;
        }
        catch (BenchmarkException exception)
        {
            await error.WriteLineAsync(exception.Message).ConfigureAwait(false);
            return Failed;
        }
    }

    /// <summary>Reads the options of the run command.</summary>
    /// <param name="arguments">The command line, the command first.</param>
    /// <param name="workingDirectory">The folder a path that is not full is taken from.</param>
    /// <param name="mistake">What is wrong with the command line, where something is.</param>
    /// <returns>The options, or <see langword="null"/> where the command line cannot be followed.</returns>
    internal static CompareOptions? TryReadCompareOptions(IReadOnlyList<string> arguments, string workingDirectory, out string mistake)
    {
        if (arguments.Count < 3 || arguments[1].StartsWith("--", StringComparison.Ordinal) || arguments[2].StartsWith("--", StringComparison.Ordinal))
        {
            mistake = "compare needs two runs' files, the earlier first, before any option.";
            return null;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 3; index < arguments.Count; index += 2)
        {
            if (Array.IndexOf(CompareOptionNames, arguments[index]) < 0)
            {
                mistake = $"'{arguments[index]}' is not an option of compare.";
                return null;
            }

            if (index + 1 == arguments.Count)
            {
                mistake = $"{arguments[index]} is given nothing.";
                return null;
            }

            values[arguments[index]] = arguments[index + 1];
        }

        var beyond = CompareOptions.DefaultBeyond;
        if (values.TryGetValue("--beyond", out var part)
            && (!double.TryParse(part, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out beyond) || beyond is < 0 or >= 10))
        {
            mistake = $"--beyond is {part}; it is a part of a time, as 0.1 for a tenth.";
            return null;
        }

        mistake = string.Empty;
        return new CompareOptions
        {
            EarlierFile = Path.GetFullPath(arguments[1], workingDirectory),
            LaterFile = Path.GetFullPath(arguments[2], workingDirectory),
            Contenders = SplitNames(values.GetValueOrDefault("--contenders")),
            CaseFilter = values.GetValueOrDefault("--cases"),
            Beyond = beyond,
        };
    }

    internal static RunOptions? TryReadRunOptions(IReadOnlyList<string> arguments, string workingDirectory, out string mistake)
    {
        if (arguments.Count < 2 || arguments[1].StartsWith("--", StringComparison.Ordinal))
        {
            mistake = "run needs a suite's file, before any option.";
            return null;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 2; index < arguments.Count; index += 2)
        {
            if (Array.IndexOf(RunOptionNames, arguments[index]) < 0)
            {
                mistake = $"'{arguments[index]}' is not an option of run.";
                return null;
            }

            if (index + 1 == arguments.Count)
            {
                mistake = $"{arguments[index]} is given nothing.";
                return null;
            }

            values[arguments[index]] = arguments[index + 1];
        }

        if (!TryReadNumber(values, "--rounds", 1, out var rounds, out mistake)
            || !TryReadNumber(values, "--minimum-milliseconds", 1, out var milliseconds, out mistake)
            || !TryReadNumber(values, "--order-seed", 0, out var seed, out mistake)
            || !TryReadNumber(values, "--time-limit", 1, out var limit, out mistake)
            || !TryReadNumber(values, "--case-timeout", 1, out var caseTimeout, out mistake))
        {
            return null;
        }

        double? settle = null;
        if (values.TryGetValue("--settle-within", out var part))
        {
            if (!double.TryParse(part, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var given) || given is < 0 or >= 1)
            {
                mistake = $"--settle-within is {part}; it is a part of one, as 0.02, and 0 for every round.";
                return null;
            }

            settle = given;
        }

        int? core = null;
        if (values.TryGetValue("--core", out var where))
        {
            if (where == "any")
            {
                core = -1;
            }
            else if (!TryReadNumber(values, "--core", 0, out core, out mistake))
            {
                return null;
            }
        }

        var build = values.GetValueOrDefault("--build", "always");
        if (build is not ("always" or "never"))
        {
            mistake = $"--build is {build}; it is always or never.";
            return null;
        }

        mistake = string.Empty;
        return new RunOptions
        {
            SuiteFile = Path.GetFullPath(arguments[1], workingDirectory),
            Preset = values.GetValueOrDefault("--preset"),
            Sets = SplitNames(values.GetValueOrDefault("--sets")),
            Reference = values.GetValueOrDefault("--reference"),
            Contenders = SplitNames(values.GetValueOrDefault("--contenders")),
            CaseFilter = values.GetValueOrDefault("--cases"),
            Rounds = rounds,
            MinimumMilliseconds = milliseconds,
            SettleWithin = settle,
            Results = values.TryGetValue("--results", out var results) ? Path.GetFullPath(results, workingDirectory) : null,
            OrderSeed = seed,
            TimeLimitSeconds = limit,
            CaseTimeoutSeconds = caseTimeout,
            Core = core,
            ShouldBuild = build == "always",
        };
    }

    private static string[]? SplitNames(string? names) =>
        names?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // A whole number an option is given, no less than the least it may
    // be; nothing where the option is not given.
    private static bool TryReadNumber(Dictionary<string, string> values, string option, int least, out int? number, out string mistake)
    {
        number = null;
        mistake = string.Empty;
        if (!values.TryGetValue(option, out var text))
        {
            return true;
        }

        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var given) || given < least)
        {
            mistake = $"{option} is {text}; it is a whole number, {least} or more.";
            return false;
        }

        number = given;
        return true;
    }
}
