namespace Dracocephalum.Benchmarking.Shims.MatmulReferee;

/// <summary>
/// The referee of the suite <c>matmul</c>: a shim that gives each element
/// of a product correctly rounded, the sum worked out with nothing
/// rounded and rounded once to the case's type. It is timed against
/// nobody, and says so where it is asked for a time.
/// </summary>
internal static class RefereeShim
{
    /// <summary>Takes requests until it is told to quit or its input ends.</summary>
    /// <param name="input">Where the driver's lines come from.</param>
    /// <param name="output">Where the answers go.</param>
    /// <returns>Zero.</returns>
    public static int Run(TextReader input, TextWriter output) =>
        Shim.Run(input, output, ["lehmer"], static _ => throw new ShimException("the referee gives values and is timed against nobody"), Multiply);

    /// <summary>Gives a case's product, each element correctly rounded.</summary>
    /// <param name="asked">The case.</param>
    /// <returns>The elements, a column after another, each as a double.</returns>
    /// <exception cref="ShimException">The case is not one the referee has.</exception>
    internal static IReadOnlyList<double> Multiply(ShimCase asked)
    {
        // Six sizes say how the matrices lie in their arrays, which changes
        // no value of them: the referee works on the values.
        if (asked.Parameters.Count is not (3 or 6))
        {
            throw new ShimException("the case is not of three sizes or of six");
        }

        if (asked.Kind is not ("uniform" or "wide"))
        {
            throw new ShimException("the kind of data is not one this shim has");
        }

        if (asked.Type is not ("double" or "single"))
        {
            throw new ShimException("the type is not one this shim has");
        }

        var (rows, columns, shared) = ((int)asked.Parameters[0], (int)asked.Parameters[1], (int)asked.Parameters[2]);
        var isSingle = asked.Type == "single";
        var isWide = asked.Kind == "wide";

        // The data as every shim makes it: the first matrix a column
        // after another, then the second, each value rounded to the
        // case's type before anything is worked out of it.
        var generator = new LehmerGenerator(asked.Seed);
        var left = new double[(long)rows * shared];
        var right = new double[(long)shared * columns];
        for (var index = 0; index < left.Length; index++)
        {
            left[index] = isSingle ? (float)generator.Draw(isWide) : generator.Draw(isWide);
        }

        for (var index = 0; index < right.Length; index++)
        {
            right[index] = isSingle ? (float)generator.Draw(isWide) : generator.Draw(isWide);
        }

        var product = new double[(long)rows * columns];
        for (var column = 0; column < columns; column++)
        {
            for (var row = 0; row < rows; row++)
            {
                var sum = default(ExactSum);
                for (var step = 0; step < shared; step++)
                {
                    sum.AddProduct(left[row + ((long)step * rows)], right[step + ((long)column * shared)]);
                }

                product[row + ((long)column * rows)] = isSingle ? sum.ToSingle() : sum.ToDouble();
            }
        }

        return product;
    }
}
