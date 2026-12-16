using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// <c>RANDOM_NUMBER</c> and <c>RANDOM_SEED</c>: the numbers the reference
/// compiler's library gives for the same seed, bit for bit, as a program
/// built by it printed them; and a generator of the context's own that
/// starts from the system's entropy until a seed is put.
/// </summary>
public unsafe class FortranRandomTests
{
    // A seed a program might put, 12345 times its place less seven.
    private static readonly int[] Seed = [12338, 24683, 37028, 49373, 61718, 74063, 86408, 98753];

    [Fact]
    public void RandomNumber_WhenASeedIsPut_ShouldGiveTheReferenceCompilersNumbersAndSeed()
    {
        // Arrange
        using var context = Create();
        var got = new int[8];
        var back = new int[8];
        var singles = new float[5];
        var doubles = new double[3];

        // Act
        Put(context, Seed);
        Get(context, got);
        fixed (float* single = singles)
        {
            for (var index = 0; index < singles.Length; index++)
            {
                Fortran.RandomNumber(context, single + index);
            }
        }

        fixed (double* @double = doubles)
        {
            for (var index = 0; index < doubles.Length; index++)
            {
                Fortran.RandomNumber(context, @double + index);
            }
        }

        Get(context, back);

        // Assert
        got.ShouldBe(Seed);
        singles.Select(BitConverter.SingleToUInt32Bits).ShouldBe([0x3EF9768Au, 0x3C541D80u, 0x3F438513u, 0x3E9FAC84u, 0x3D86C098u]);
        doubles.Select(BitConverter.DoubleToUInt64Bits).ShouldBe([0x3FB6A304B4A29A08ul, 0x3FBB2B22164C2878ul, 0x3FB12F7289F2CB78ul]);
        back.ShouldBe([-1145883792, -1428055775, 1404260770, 378875709, 1456134158, -1239831424, 2060454445, 1396978643]);
    }

    [Fact]
    public void RandomNumber_WhenTheSeedGotIsPutAgain_ShouldGoOnAsFromWhereItWasGot()
    {
        // Arrange
        using var context = Create();
        var back = new int[8];
        Put(context, Seed);
        Draw(context, 8);
        Get(context, back);

        // Act
        var first = Draw(context, 4);
        Put(context, back);
        var again = Draw(context, 4);

        // Assert: as the reference compiler gave them.
        first.ShouldBe(again);
        first.Select(BitConverter.SingleToUInt32Bits).ShouldBe([0x3BA9DC00u, 0x3F367B82u, 0x3EA0ABB2u, 0x3F674ABCu]);
    }

    [Fact]
    public void RandomNumber_WhenTheSeedIsAllZeros_ShouldGiveTheReferenceCompilersNumber()
    {
        // Arrange
        using var context = Create();

        // Act
        Put(context, new int[8]);
        var drawn = Draw(context, 1);

        // Assert
        BitConverter.SingleToUInt32Bits(drawn[0]).ShouldBe(0x3EF13114u);
    }

    [Fact]
    public void RandomSeed_WhenAskedItsSize_ShouldGiveEight()
    {
        // Arrange
        using var context = Create();
        var size = 0;

        // Act
        Fortran.RandomSeed(context, &size);

        // Assert
        size.ShouldBe(Fortran.RandomSeedSize);
        size.ShouldBe(8);
    }

    [Fact]
    public void RandomNumber_WhenNoSeedIsPut_ShouldDrawFromTheSystemsEntropyInEachContext()
    {
        // Arrange
        using var one = Create();
        using var other = Create();

        // Act
        var first = Draw(one, 16);
        var second = Draw(other, 16);

        // Assert
        first.ShouldAllBe(value => value >= 0 && value < 1);
        first.ShouldNotBe(second);
    }

    [Fact]
    public void RandomSeed_WhenGivenNothing_ShouldStartAgainFromTheSystemsEntropy()
    {
        // Arrange
        using var context = Create();
        Put(context, Seed);
        var seeded = Draw(context, 8);

        // Act
        Fortran.RandomSeed(context);
        var after = Draw(context, 8);

        // Assert
        after.ShouldNotBe(seeded);
    }

    [Theory]
    [InlineData("PUT")]
    [InlineData("GET")]
    public void RandomSeed_WhenTheArrayIsSmallerThanASeed_ShouldRefuseAndSayWhich(string name)
    {
        // Arrange
        using var context = Create();
        var seed = new int[7];

        // Act
        var exception = Should.Throw<ArgumentException>(() =>
        {
            fixed (int* first = seed)
            {
                if (name == "PUT")
                {
                    Fortran.RandomSeed(context, null, first, seed.Length);
                }
                else
                {
                    Fortran.RandomSeed(context, null, null, 0, first, seed.Length);
                }
            }
        });

        // Assert
        exception.Message.ShouldStartWith($"The array {name} of RANDOM_SEED has 7 elements, and a seed has 8.");
        exception.ParamName.ShouldBe(name.ToLowerInvariant());
    }

    [Fact]
    public void RandomSeed_WhenGivenMoreThanOne_ShouldRefuse()
    {
        // Arrange
        using var context = Create();
        var size = new int[1];
        var seed = new int[8];

        // Act & Assert
        Should.Throw<ArgumentException>(() =>
        {
            fixed (int* first = seed, asked = size)
            {
                Fortran.RandomSeed(context, asked, first, seed.Length);
            }
        });
    }

    private static FortranContext Create() => new(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

    private static void Put(FortranContext context, int[] seed)
    {
        fixed (int* first = seed)
        {
            Fortran.RandomSeed(context, null, first, seed.Length);
        }
    }

    private static void Get(FortranContext context, int[] seed)
    {
        fixed (int* first = seed)
        {
            Fortran.RandomSeed(context, null, null, 0, first, seed.Length);
        }
    }

    private static float[] Draw(FortranContext context, int count)
    {
        var drawn = new float[count];
        fixed (float* first = drawn)
        {
            for (var index = 0; index < count; index++)
            {
                Fortran.RandomNumber(context, first + index);
            }
        }

        return drawn;
    }
}
