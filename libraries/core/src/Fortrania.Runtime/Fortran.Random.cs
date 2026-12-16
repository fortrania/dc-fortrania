// SPDX-License-Identifier: Apache-2.0
// Part of the Fortrania runtime, which code translated from FORTRAN 77 calls.

#nullable enable

using System;

namespace Fortrania.Runtime;

/// <content>
/// <c>RANDOM_NUMBER</c> and <c>RANDOM_SEED</c>, which draw from and seed the
/// generator of the context they are given: <see cref="FortranRandom"/> has
/// how.
/// </content>
#if FORTRANIA_RUNTIME_INTERNAL
internal
#else
public
#endif
static unsafe partial class Fortran
{
    /// <summary>How many default integers a seed is: what <c>RANDOM_SEED ( SIZE = n )</c> gives, as the reference compiler's.</summary>
    public const int RandomSeedSize = FortranRandom.SeedSize;

    /// <summary><c>CALL RANDOM_NUMBER ( HARVEST )</c> of a default real: one value from the context's generator.</summary>
    /// <param name="context">The context whose generator it is.</param>
    /// <param name="harvest">Is set to the value, at least 0 and less than 1. An array is given one element at a time, in the order its elements lie.</param>
    public static void RandomNumber(FortranContext context, float* harvest)
    {
        // The upper 24 bits of the upper half, as many as the real holds:
        // a whole number under 2 to the 32nd, made exactly a real and
        // brought under 1 exactly.
        var bits = (uint)(context.Random.Next() >> 32) & 0xFFFFFF00;
        *harvest = MathF.ScaleB(bits, -32);
    }

    /// <summary><c>CALL RANDOM_NUMBER ( HARVEST )</c> of a double precision real: one value from the context's generator.</summary>
    /// <param name="context">The context whose generator it is.</param>
    /// <param name="harvest">Is set to the value, at least 0 and less than 1. An array is given one element at a time, in the order its elements lie.</param>
    public static void RandomNumber(FortranContext context, double* harvest)
    {
        // The upper 53 bits, as the default real takes its 24.
        var bits = context.Random.Next() & 0xFFFFFFFFFFFFF800;
        *harvest = Math.ScaleB(bits, -64);
    }

    /// <summary><c>CALL RANDOM_SEED</c>: the context's generator starts again from the system's entropy.</summary>
    /// <param name="context">The context whose generator it is.</param>
    public static void RandomSeed(FortranContext context) => context.Random.Seed();

    /// <summary><c>CALL RANDOM_SEED ( SIZE )</c>.</summary>
    /// <param name="context">The context whose generator it is.</param>
    /// <param name="size">Is set to <see cref="RandomSeedSize"/>; nothing where it is left out.</param>
    public static void RandomSeed(FortranContext context, int* size) => RandomSeed(context, size, null, 0, null, 0);

    /// <summary><c>CALL RANDOM_SEED ( SIZE, PUT )</c>, of which a program gives one.</summary>
    /// <param name="context">The context whose generator it is.</param>
    /// <param name="size">Is set to <see cref="RandomSeedSize"/>; nothing where it is left out.</param>
    /// <param name="put">The seed to start the generator from; nothing where it is left out.</param>
    /// <param name="putLength">How many elements <paramref name="put"/> has, of which the first <see cref="RandomSeedSize"/> are read.</param>
    public static void RandomSeed(FortranContext context, int* size, int* put, int putLength) => RandomSeed(context, size, put, putLength, null, 0);

    /// <summary><c>CALL RANDOM_SEED ( SIZE, PUT, GET )</c>, of which a program gives one, or none.</summary>
    /// <param name="context">The context whose generator it is.</param>
    /// <param name="size">Is set to <see cref="RandomSeedSize"/>; nothing where it is left out.</param>
    /// <param name="put">The seed to start the generator from; nothing where it is left out.</param>
    /// <param name="putLength">How many elements <paramref name="put"/> has, of which the first <see cref="RandomSeedSize"/> are read.</param>
    /// <param name="get">Is set to the seed the generator would go on from, were it put; nothing where it is left out.</param>
    /// <param name="getLength">How many elements <paramref name="get"/> has, of which the first <see cref="RandomSeedSize"/> are set.</param>
    /// <exception cref="ArgumentException">
    /// More than one of <paramref name="size"/>, <paramref name="put"/> and
    /// <paramref name="get"/> is given, which a translation never calls; or
    /// <paramref name="put"/> or <paramref name="get"/> has fewer elements
    /// than a seed, as the reference compiler ends such a program.
    /// </exception>
    public static void RandomSeed(FortranContext context, int* size, int* put, int putLength, int* get, int getLength)
    {
        var given = (size is not null ? 1 : 0) + (put is not null ? 1 : 0) + (get is not null ? 1 : 0);
        if (given > 1)
        {
            throw new ArgumentException("RANDOM_SEED takes one of SIZE, PUT and GET at most.");
        }

        if (given == 0)
        {
            context.Random.Seed();
        }
        else if (size is not null)
        {
            *size = RandomSeedSize;
        }
        else if (put is not null)
        {
            RequireSeedLength(putLength, nameof(put));
            context.Random.Put(new ReadOnlySpan<int>(put, RandomSeedSize));
        }
        else
        {
            RequireSeedLength(getLength, nameof(get));
            context.Random.Get(new Span<int>(get, RandomSeedSize));
        }
    }

    private static void RequireSeedLength(int length, string name)
    {
        if (length < RandomSeedSize)
        {
            throw new ArgumentException($"The array {name.ToUpperInvariant()} of RANDOM_SEED has {length} elements, and a seed has {RandomSeedSize}.", name);
        }
    }
}
