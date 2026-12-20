using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using Fortrania.Runtime;

namespace Fortrania.Benchmarks;

/// <summary>
/// The race of the kernel's product of matrices: the runtime as it is in
/// the tree against a build of it saved earlier, both loaded into one
/// process and called in turn, for strict arithmetic and each level of
/// fused; with how near each came to the exact product. The quick check
/// that a change left things on a par, in a minute or two; a fuller one
/// for a milestone.
/// </summary>
/// <remarks>
/// Each copy of the runtime is reached as generated code reaches it, by
/// <c>FortranContext.MultiplyMatrices</c>, found by name: a saved build is
/// of another commit, whose inner routines may differ, and that entry is
/// what a program pays for. The arithmetic and the level are the
/// process's, read once, so each is raced in a process of its own, which
/// this starts.
/// </remarks>
internal static unsafe class KernelRace
{
    /// <summary>The word that asks for the race.</summary>
    internal const string Word = "race";

    // The word a process this starts is given, with its shapes.
    internal const string ChildWord = "race-one";

    // What a race takes by default, as rows, columns and products summed:
    // a very small product, a matrix by a vector, a small product read
    // where it lies, and one packed.
    private static readonly int[][] QuickShapes = [[8, 8, 8], [64, 1, 64], [64, 56, 64], [256, 252, 256]];

    // And for a milestone: the least, one element, a vector on either
    // side, products of few terms and of many, and a large one.
    private static readonly int[][] FullShapes = [[3, 3, 3], [1, 1, 64], [64, 1, 64], [1, 64, 64], [2000, 1, 100], [8, 8, 8], [64, 56, 64], [256, 252, 256], [1024, 1020, 32], [512, 510, 2048], [1024, 1020, 1024]];

    // The lengths of sum the nearness is measured at: within a block, a
    // few blocks, and enough of them to be compensated.
    private static readonly int[] Lengths = [32, 1024, 4096];

    private static readonly string[] Configurations = ["strict", nameof(FusedArithmeticAccuracy.Normal), nameof(FusedArithmeticAccuracy.High), nameof(FusedArithmeticAccuracy.Higher), nameof(FusedArithmeticAccuracy.Highest)];

    // The product of two matrices as generated code calls it.
    private delegate void Multiply(double* left, long leftColumnStride, double* right, long rightColumnStride, double* product, long rows, long columns, long shared);

    /// <summary>Runs what the arguments ask: saves the build, races it, or races for one configuration as a process this started.</summary>
    /// <param name="arguments">The arguments after the word.</param>
    /// <param name="isChild">Whether this process was started by a race, for one configuration.</param>
    /// <returns>Zero, or what went wrong.</returns>
    internal static int Run(ReadOnlySpan<string> arguments, bool isChild)
    {
        if (isChild)
        {
            return RaceOne(arguments[0], arguments[1], arguments[2]);
        }

        string? save = null;
        string? against = null;
        var isFull = false;
        for (var index = 0; index < arguments.Length; index++)
        {
            switch (arguments[index])
            {
                case "--full":
                    isFull = true;
                    break;
                case "--save" when index + 1 < arguments.Length:
                    save = arguments[++index];
                    break;
                case "--against" when index + 1 < arguments.Length:
                    against = arguments[++index];
                    break;
                default:
                    Console.Error.WriteLine($"Usage: {Word} [--full] [--save <folder>] [--against <folder>]");
                    return 2;
            }
        }

        var runtime = typeof(Fortran).Assembly.Location;
        if (save is not null)
        {
            Directory.CreateDirectory(save);
            File.Copy(runtime, Path.Combine(save, Path.GetFileName(runtime)), overwrite: true);
            Console.WriteLine($"Saved the runtime as built to {save}.");
            if (against is null)
            {
                return 0;
            }
        }

        // With nothing saved to race, the build races itself: every ratio
        // is then one, and how far from one they come is the noise.
        var before = against is null ? runtime : Path.Combine(against, Path.GetFileName(runtime));
        if (!File.Exists(before))
        {
            Console.Error.WriteLine($"No runtime is saved in {against}. Save one there first, with --save.");
            return 1;
        }

        var shapes = string.Join(';', (isFull ? FullShapes : QuickShapes).Select(shape => string.Join(' ', shape)));
        Console.WriteLine(against is null ? "The build against itself: the ratios are the noise." : $"The build in the tree against the one saved in {against}; below one is faster.");
        Console.WriteLine();
        Console.WriteLine("| Arithmetic | Rows, columns, summed | Ratio | Middle half | Saved ns | Tree ns | |");
        Console.WriteLine("|---|---|--:|---|--:|--:|---|");
        var errors = new List<string>();
        foreach (var configuration in Configurations)
        {
            foreach (var line in RunChild(configuration, before, shapes))
            {
                if (line.StartsWith("error ", StringComparison.Ordinal))
                {
                    errors.Add(line["error ".Length..]);
                }
                else
                {
                    Console.WriteLine(line);
                }
            }
        }

        Console.WriteLine();
        Console.WriteLine("Mean error against the exact product, values from -0.5 to 0.5, by products summed:");
        Console.WriteLine();
        Console.WriteLine($"| Arithmetic | Build | {string.Join(" | ", Lengths)} |");
        Console.WriteLine($"|---|---|{string.Concat(Lengths.Select(_ => "--:|"))}");
        foreach (var line in errors)
        {
            Console.WriteLine(line);
        }

        return 0;
    }

    // One configuration in a process of its own, which reads the
    // arithmetic and the level as any program's would be read.
    private static List<string> RunChild(string configuration, string before, string shapes)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath ?? throw new InvalidOperationException("The process has no path to start again."))
        {
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        if (!string.Equals(Path.GetFileNameWithoutExtension(start.FileName), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            start.ArgumentList.Add(ChildWord);
        }
        else
        {
            start.ArgumentList.Add(typeof(KernelRace).Assembly.Location);
            start.ArgumentList.Add(ChildWord);
        }

        start.ArgumentList.Add(configuration);
        start.ArgumentList.Add(before);
        start.ArgumentList.Add(shapes);
        var isFused = configuration != "strict";
        start.Environment["FORTRANIA_EnableFusedArithmetic"] = isFused ? "1" : "0";
        start.Environment["FORTRANIA_FusedArithmeticAccuracy"] = isFused ? configuration : string.Empty;
        using var child = Process.Start(start) ?? throw new InvalidOperationException("The race could not start a process.");
        var lines = new List<string>();
        while (child.StandardOutput.ReadLine() is { } line)
        {
            lines.Add(line);
        }

        child.WaitForExit();
        return lines;
    }

    // The race for the arithmetic this process was started with.
    private static int RaceOne(string configuration, string before, string shapes)
    {
        var saved = CreateMultiply(new AssemblyLoadContext("saved").LoadFromAssemblyPath(Path.GetFullPath(before)));
        var tree = CreateMultiply(typeof(Fortran).Assembly);
        var runner = new PairedRunner(TimeProvider.System);
        foreach (var shape in shapes.Split(';'))
        {
            var sizes = shape.Split(' ').Select(size => int.Parse(size, CultureInfo.InvariantCulture)).ToArray();
            int rows = sizes[0], columns = sizes[1], shared = sizes[2];
            var left = (double*)NativeMemory.AlignedAlloc((nuint)((long)rows * shared * sizeof(double)), 64);
            var right = (double*)NativeMemory.AlignedAlloc((nuint)((long)shared * columns * sizeof(double)), 64);
            var product = (double*)NativeMemory.AlignedAlloc((nuint)((long)rows * columns * sizeof(double)), 64);
            Fill(new Random(1), new Span<double>(left, rows * shared));
            Fill(new Random(2), new Span<double>(right, shared * columns));
            var result = runner.Measure(
                () => saved(left, rows, right, shared, product, rows, columns, shared),
                () => tree(left, rows, right, shared, product, rows, columns, shared),
                1);
            var verdict = !result.IsDifferent ? "same" : result.Ratio < 1 ? "faster" : "slower";
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"| {configuration} | {rows} by {columns}, {shared} | {result.Ratio:0.00} | {result.LowerQuartile:0.00} to {result.UpperQuartile:0.00} | {result.BaselineNanoseconds:0} | {result.CandidateNanoseconds:0} | {verdict} |"));
            NativeMemory.AlignedFree(left);
            NativeMemory.AlignedFree(right);
            NativeMemory.AlignedFree(product);
        }

        Console.WriteLine($"error | {configuration} | saved | {string.Join(" | ", Lengths.Select(length => FormatError(GetMeanError(saved, length))))} |");
        Console.WriteLine($"error | {configuration} | tree | {string.Join(" | ", Lengths.Select(length => FormatError(GetMeanError(tree, length))))} |");
        return 0;
    }

    // A context of the assembly given, made as a program's is, and its
    // product of matrices of double precision. The types are found by
    // name, since a saved build's are its own and not this program's.
    private static Multiply CreateMultiply(Assembly runtime)
    {
        Type Find(string name) => runtime.GetType("Fortrania.Runtime." + name, throwOnError: true) ?? throw new InvalidOperationException(name);
        var heap = Find("FortranHeap").GetProperty("Native")?.GetValue(null);
        var clock = Find("FortranClock").GetProperty("System")?.GetValue(null);
        var providers = Array.CreateInstance(Find("IFortranFileProvider"), 0);
        var io = Activator.CreateInstance(Find("FortranIO"), Activator.CreateInstance(Find("FortranIOOptions")), heap, providers, null);
        var context = Activator.CreateInstance(Find("FortranContext"), Activator.CreateInstance(Find("FortranContextOptions")), clock, heap, io)
            ?? throw new InvalidOperationException("No context could be made of the runtime.");
        var method = context.GetType().GetMethod("MultiplyMatrices")
            ?? throw new InvalidOperationException($"The runtime at {runtime.Location} has no product of matrices on its context: it was saved before the context had one.");
        return method.MakeGenericMethod(typeof(double)).CreateDelegate<Multiply>(context);
    }

    // The mean error of each element of a small product whose sums are of
    // the length given, against the exact sum, as a part of the sum of
    // its products' sizes.
    private static double GetMeanError(Multiply multiply, int shared)
    {
        const int Rows = 8;
        const int Columns = 8;
        var left = new double[Rows * shared];
        var right = new double[shared * Columns];
        var product = new double[Rows * Columns];
        Fill(new Random(shared), left);
        Fill(new Random(shared + 1), right);
        fixed (double* l = left, r = right, p = product)
        {
            multiply(l, Rows, r, shared, p, Rows, Columns, shared);
        }

        var total = 0.0;
        for (var column = 0; column < Columns; column++)
        {
            for (var row = 0; row < Rows; row++)
            {
                var exact = BigInteger.Zero;
                var size = BigInteger.Zero;
                for (var step = 0; step < shared; step++)
                {
                    var term = ToWhole(left[row + (step * Rows)], 1074) * ToWhole(right[step + (column * shared)], 1074);
                    exact += term;
                    size += BigInteger.Abs(term);
                }

                var error = BigInteger.Abs(ToWhole(product[row + (column * Rows)], 2148) - exact);
                total += error.IsZero ? 0 : Math.Exp(BigInteger.Log(error) - BigInteger.Log(size));
            }
        }

        return total / (Rows * Columns);
    }

    // The value as a whole number of 2^-power, exactly: every finite
    // double is a whole number of 2^-1074.
    private static BigInteger ToWhole(double value, int power)
    {
        var bits = BitConverter.DoubleToInt64Bits(value);
        var exponent = (int)((bits >> 52) & 0x7FF);
        var mantissa = bits & 0xF_FFFF_FFFF_FFFFL;
        if (exponent == 0)
        {
            exponent = 1;
        }
        else
        {
            mantissa |= 1L << 52;
        }

        var whole = new BigInteger(mantissa) << (exponent - 1075 + power);
        return bits < 0 ? -whole : whole;
    }

    private static void Fill(Random random, Span<double> values)
    {
        for (var index = 0; index < values.Length; index++)
        {
            values[index] = random.NextDouble() - 0.5;
        }
    }

    private static string FormatError(double error) => error.ToString("0.0E0", CultureInfo.InvariantCulture);
}
