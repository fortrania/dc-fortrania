using System.Numerics;
using System.Runtime.InteropServices;
using Fortrania.Runtime;

namespace Dracocephalum.Benchmarking.Shims.Matmul;

/// <summary>
/// The shim of the suite <c>matmul</c> for the runtime's kernel, called
/// through a context as translated code calls it. The lines, the
/// generator, the checksums and the timing are the driver's,
/// <see cref="Shim"/>; what is here is the data of a product and the
/// product.
/// </summary>
/// <remarks>
/// The arithmetic and its level are the process's, which the suite's
/// file sets by the environment a contender is run with.
/// </remarks>
internal static unsafe class KernelShim
{
    /// <summary>Takes cases until it is told to quit or its input ends.</summary>
    /// <param name="input">Where the driver's lines come from.</param>
    /// <param name="output">Where the answers go.</param>
    /// <returns>Zero.</returns>
    public static int Run(TextReader input, TextWriter output)
    {
        using var io = new FortranIO(new FortranIOOptions(), FortranHeap.Native, [], null);
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, io);
        return Shim.Run(input, output, ["lehmer"], asked => Take(context, asked, shouldGiveValues: false).Result, asked => Take(context, asked, shouldGiveValues: true).Values);
    }

    private static (ShimResult Result, IReadOnlyList<double> Values) Take(FortranContext context, ShimCase asked, bool shouldGiveValues)
    {
        if (asked.Parameters.Count != 3)
        {
            throw new ShimException("the case is not of three sizes");
        }

        if (asked.Kind is not ("uniform" or "wide"))
        {
            throw new ShimException("the kind of data is not one this shim has");
        }

        var (rows, columns, shared) = ((int)asked.Parameters[0], (int)asked.Parameters[1], (int)asked.Parameters[2]);
        return asked.Type switch
        {
            "double" => Time<double>(context, asked, rows, columns, shared, shouldGiveValues),
            "single" => Time<float>(context, asked, rows, columns, shared, shouldGiveValues),
            _ => throw new ShimException("the type is not one this shim has"),
        };
    }

    // The product timed, or worked out once and its values given.
    private static (ShimResult Result, IReadOnlyList<double> Values) Time<T>(FortranContext context, ShimCase asked, int rows, int columns, int shared, bool shouldGiveValues)
        where T : unmanaged, INumber<T>
    {
        var left = (T*)NativeMemory.AlignedAlloc((nuint)((long)rows * shared * sizeof(T)), 64);
        var right = (T*)NativeMemory.AlignedAlloc((nuint)((long)shared * columns * sizeof(T)), 64);
        var product = (T*)NativeMemory.AlignedAlloc((nuint)((long)rows * columns * sizeof(T)), 64);
        try
        {
            // The first matrix a column after another, then the second,
            // as the Fortran shim fills them.
            var isWide = asked.Kind == "wide";
            var generator = new LehmerGenerator(asked.Seed);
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

            if (shouldGiveValues)
            {
                context.MultiplyMatrices(left, rows, right, shared, product, rows, columns, shared);
                var values = new double[(long)rows * columns];
                for (var index = 0; index < values.Length; index++)
                {
                    values[index] = double.CreateTruncating(product[index]);
                }

                return (default, values);
            }

            var (nanoseconds, repetitions) = Shim.TimeFastestBatch(asked.MinimumNanoseconds, turns =>
            {
                for (long turn = 0; turn < turns; turn++)
                {
                    context.MultiplyMatrices(left, rows, right, shared, product, rows, columns, shared);
                }
            });

            var ofResult = default(BitChecksum);
            for (long index = 0; index < (long)rows * columns; index++)
            {
                ofResult.Take(double.CreateTruncating(product[index]));
            }

            return (new ShimResult(nanoseconds, repetitions, ofData.ToString(), ofResult.ToString()), []);
        }
        finally
        {
            NativeMemory.AlignedFree(left);
            NativeMemory.AlignedFree(right);
            NativeMemory.AlignedFree(product);
        }
    }
}
