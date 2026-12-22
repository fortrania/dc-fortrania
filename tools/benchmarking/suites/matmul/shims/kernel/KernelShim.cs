using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using Fortrania.Runtime;

namespace Dracocephalum.Benchmarking.Shims.Matmul;

/// <summary>
/// The shim of the suite <c>matmul</c> for the runtime's kernel, called
/// through a context as translated code calls it. It takes cases by
/// lines, as the driver's <c>ShimProtocol</c> has them, and answers as
/// the Fortran shim beside it does: the same generator, the same
/// checksums, the fastest of five batches.
/// </summary>
/// <remarks>
/// The arithmetic and its level are the process's, which the suite's
/// file sets by the environment a contender is run with.
/// </remarks>
internal static unsafe class KernelShim
{
    // How many batches of repetitions a case is timed in.
    private const int Batches = 5;

    /// <summary>Takes cases until it is told to quit or its input ends.</summary>
    /// <param name="input">Where the driver's lines come from.</param>
    /// <param name="output">Where the answers go.</param>
    /// <returns>Zero.</returns>
    public static int Run(TextReader input, TextWriter output)
    {
        using var io = new FortranIO(new FortranIOOptions(), FortranHeap.Native, [], null);
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, io);
        output.WriteLine("ready lehmer");
        output.Flush();
        while (input.ReadLine() is { } line && line != "quit")
        {
            output.WriteLine(Answer(context, line));
            output.Flush();
        }

        return 0;
    }

    // The answer to a line: a result, or an error and why.
    private static string Answer(FortranContext context, string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var number = words.Length > 1 ? words[1] : "0";
        if (words.Length != 11
            || words[0] != "case"
            || words[7] != "3"
            || !long.TryParse(words[5], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seed)
            || !long.TryParse(words[6], NumberStyles.None, CultureInfo.InvariantCulture, out var minimum)
            || !int.TryParse(words[8], NumberStyles.None, CultureInfo.InvariantCulture, out var rows)
            || !int.TryParse(words[9], NumberStyles.None, CultureInfo.InvariantCulture, out var columns)
            || !int.TryParse(words[10], NumberStyles.None, CultureInfo.InvariantCulture, out var shared))
        {
            return $"error {number} the line is no case of three sizes";
        }

        if (words[4] != "lehmer")
        {
            return $"error {number} the generator is not one this shim has";
        }

        if (words[3] is not ("uniform" or "wide"))
        {
            return $"error {number} the kind of data is not one this shim has";
        }

        var isWide = words[3] == "wide";
        return words[2] switch
        {
            "double" => Time<double>(context, number, isWide, seed, minimum, rows, columns, shared),
            "single" => Time<float>(context, number, isWide, seed, minimum, rows, columns, shared),
            _ => $"error {number} the type is not one this shim has",
        };
    }

    private static string Time<T>(FortranContext context, string number, bool isWide, long seed, long minimum, int rows, int columns, int shared)
        where T : unmanaged, INumber<T>
    {
        var left = (T*)NativeMemory.AlignedAlloc((nuint)((long)rows * shared * sizeof(T)), 64);
        var right = (T*)NativeMemory.AlignedAlloc((nuint)((long)shared * columns * sizeof(T)), 64);
        var product = (T*)NativeMemory.AlignedAlloc((nuint)((long)rows * columns * sizeof(T)), 64);
        try
        {
            // The first matrix a column after another, then the second,
            // as the Fortran shim fills them.
            var generator = new LehmerGenerator(seed);
            var ofData = default(BitChecksum);
            for (long index = 0; index < (long)rows * shared; index++)
            {
                left[index] = T.CreateTruncating(generator.Draw(isWide));
                ofData.Take(double.CreateTruncating(left[index]));
            }

            for (long index = 0; index < (long)shared * columns; index++)
            {
                right[index] = T.CreateTruncating(generator.Draw(isWide));
                ofData.Take(double.CreateTruncating(right[index]));
            }

            // Twice as many repetitions each time, until a batch of them
            // takes a fifth of what was asked; then four batches more, and
            // the fastest of the five is what is given: a batch the system
            // took time from is slower, never faster.
            long repetitions = 1;
            long best;
            while (true)
            {
                best = TimeBatch(context, left, right, product, rows, columns, shared, repetitions);
                if (best * Batches >= minimum)
                {
                    break;
                }

                repetitions *= 2;
            }

            for (var batch = 1; batch < Batches; batch++)
            {
                best = Math.Min(best, TimeBatch(context, left, right, product, rows, columns, shared, repetitions));
            }

            var ofResult = default(BitChecksum);
            for (long index = 0; index < (long)rows * columns; index++)
            {
                ofResult.Take(double.CreateTruncating(product[index]));
            }

            return string.Create(CultureInfo.InvariantCulture, $"result {number} {Math.Max(best, 1)} {repetitions} {ofData} {ofResult}");
        }
        finally
        {
            NativeMemory.AlignedFree(left);
            NativeMemory.AlignedFree(right);
            NativeMemory.AlignedFree(product);
        }
    }

    // How many nanoseconds so many products took.
    private static long TimeBatch<T>(FortranContext context, T* left, T* right, T* product, int rows, int columns, int shared, long repetitions)
        where T : unmanaged, INumber<T>
    {
        var started = Stopwatch.GetTimestamp();
        for (long turn = 0; turn < repetitions; turn++)
        {
            context.MultiplyMatrices(left, rows, right, shared, product, rows, columns, shared);
        }

        return (long)Stopwatch.GetElapsedTime(started).TotalNanoseconds;
    }
}
