using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The elements of a named constant that is an array of numbers, as a
/// translation gives them: a property's span of constants, whose address a
/// method takes and passes on as a character constant's. The address is to
/// be one that never moves, on a machine of either byte order: the image's
/// own where the machine keeps the least significant byte first, and on one
/// that keeps the most first, the copy in that order the runtime makes.
/// These run on such a machine too, emulated, where the workflow of that
/// name is started.
/// </summary>
public unsafe class FortranConstantArrayTests
{
    private static ReadOnlySpan<int> Integers => [1, -2, 65536, int.MaxValue];

    private static ReadOnlySpan<float> Reals => [0.5F, -1.25F, 3F, 1E-30F];

    private static ReadOnlySpan<double> Doubles => [0.5, 1.25, -3.0, 1E+300];

    [Fact]
    public void AddrOf_WhenGivenASpanOfConstantIntegers_ShouldGiveTheNumbersInTheMachinesOrder()
    {
        // Act
        var address = Fortran.AddrOf(Integers);

        // Assert
        new[] { address[0], address[1], address[2], address[3] }.ShouldBe([1, -2, 65536, int.MaxValue]);
    }

    [Fact]
    public void AddrOf_WhenGivenASpanOfConstantReals_ShouldGiveTheNumbersInTheMachinesOrder()
    {
        // Act
        var address = Fortran.AddrOf(Reals);

        // Assert
        new[] { address[0], address[1], address[2], address[3] }.ShouldBe([0.5F, -1.25F, 3F, 1E-30F]);
    }

    [Fact]
    public void AddrOf_WhenGivenASpanOfConstantDoubles_ShouldGiveTheNumbersInTheMachinesOrder()
    {
        // Act
        var address = Fortran.AddrOf(Doubles);

        // Assert
        new[] { address[0], address[1], address[2], address[3] }.ShouldBe([0.5, 1.25, -3.0, 1E+300]);
    }

    [Fact]
    public void AddrOf_WhenGivenTheSameSpanAgainAfterCollections_ShouldGiveTheSameAddressThatStillReads()
    {
        // Arrange: a span made as an array on each call would give
        // another address each time, and one on the heap could move.
        var integers = Fortran.AddrOf(Integers);
        var doubles = Fortran.AddrOf(Doubles);

        // Act
        for (var collection = 0; collection < 3; collection++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        }

        // Assert
        ((nint)Fortran.AddrOf(Integers)).ShouldBe((nint)integers);
        ((nint)Fortran.AddrOf(Doubles)).ShouldBe((nint)doubles);
        integers[2].ShouldBe(65536);
        doubles[3].ShouldBe(1E+300);
    }
}
