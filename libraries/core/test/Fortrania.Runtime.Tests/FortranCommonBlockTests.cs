using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The common blocks of a context: declared by each library when it is
/// made, given their storage on the first use, and of a fixed size after.
/// </summary>
public unsafe class FortranCommonBlockTests
{
    private const string Numerics = "Contoso.Numerics";

    // What the methods that store first values note, which are static as
    // those of a translation are; each test that reads them sets them first.
    private static int _runs;
    private static bool _wasZero;

    [Fact]
    public void GetOrAllocate_WhenLibrariesDeclaredDifferentSizes_ShouldGiveTheBlockTheLargestAndZeroIt()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        var first = context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(First), "BLK", 16);
        var second = context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(Second), "BLK", 4096);

        // Act
        (first.Address == null).ShouldBeTrue();
        var address = first.GetOrAllocate();

        // Assert
        second.ShouldBeSameAs(first);
        first.Size.ShouldBe(4096);
        ((nint)first.Address).ShouldBe((nint)address);
        ((nint)first.GetOrAllocate()).ShouldBe((nint)address);
        new ReadOnlySpan<byte>(address, 4096).IndexOfAnyExcept((byte)0).ShouldBe(-1);
        context.Heap.GetBytes(FortranHeapUsage.CommonBlocks).ShouldBeGreaterThanOrEqualTo(4096);
    }

    [Fact]
    public void DeclareCommonBlock_WhenTheBlockHasItsStorage_ShouldTakeALibraryThatFitsAndRefuseOneThatDoesNot()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        var block = context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(First), "BLK", 64);
        var address = block.GetOrAllocate();

        // Act
        var joined = context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(Smaller), "BLK", 32);
        var refused = Should.Throw<InvalidOperationException>(() => context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(Larger), "BLK", 65));

        // Assert
        joined.ShouldBeSameAs(block);
        ((nint)joined.Address).ShouldBe((nint)address);
        block.Size.ShouldBe(64);
        refused.Message.ShouldBe(
            $"The common block BLK has its storage, 64 bytes as {typeof(First).FullName} declares it, and the library {typeof(Larger).FullName} declares it with 65. "
            + "Storage that is in use cannot grow: make the library before any procedure that uses the block runs.");
    }

    [Fact]
    public void GetOrAllocate_WhenTheBlockWasGivenWhatStoresItsFirstValues_ShouldRunItOnceOnStorageThatIsZero()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        (_runs, _wasZero) = (0, false);
        var block = context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(First), "BLK", 8, &StoreFortyOne);

        // Act: a second library of the class brings its values again.
        context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(First), "BLK", 8, &AddTenRuns);
        var address = block.GetOrAllocate();
        block.GetOrAllocate();

        // Assert
        _runs.ShouldBe(1);
        _wasZero.ShouldBeTrue();
        (*(int*)address).ShouldBe(41);
    }

    [Fact]
    public void DeclareCommonBlock_WhenAnotherLibraryGivesFirstValuesOrTheBlockHasItsStorage_ShouldRefuse()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(First), "GIVEN", 8, &StoreNothing);
        context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(First), "TAKEN", 8).GetOrAllocate();

        // Act
        var twice = Should.Throw<InvalidOperationException>(() => context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(Second), "GIVEN", 8, &StoreNothing));
        var late = Should.Throw<InvalidOperationException>(() => context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(Second), "TAKEN", 8, &StoreNothing));

        // Assert
        twice.Message.ShouldBe(
            $"The common block GIVEN is given its first values by a block data subprogram of {typeof(First).FullName}, and one of {typeof(Second).FullName} would give them too. "
            + "A block has them from one block data subprogram.");
        late.Message.ShouldBe(
            $"The common block TAKEN has its storage, and {typeof(Second).FullName} comes with its first values, which it would never be given. "
            + "Make the library before any procedure that uses the block runs.");
    }

    [Fact]
    public void DeclareCommonBlock_WhenTwoProjectsUseOneName_ShouldGiveEachItsOwnBlock()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Act
        var first = context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(First), "WORK", 8);
        var other = context.SharedMemory.DeclareCommonBlock(TestProject.Get("Contoso.Geometry"), typeof(Other), "WORK", 8);
        var blank = context.SharedMemory.DeclareCommonBlock(TestProject.Get(Numerics), typeof(First), string.Empty, 8);

        // Assert
        other.ShouldNotBeSameAs(first);
        blank.ShouldNotBeSameAs(first);
        ((nint)other.GetOrAllocate()).ShouldNotBe((nint)first.GetOrAllocate());
        other.Project.ShouldBeSameAs(TestProject.Get("Contoso.Geometry"));
        blank.Name.ShouldBeEmpty();
    }

    [Fact]
    public void DeclareCommonBlock_WhenALibraryDeclares_ShouldKnowTheBlockByTheLibrarysProject()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        var library = new OwnLibrary(context);

        // Act
        var sut = context.SharedMemory.DeclareCommonBlock(library, "BLK", 8);
        var again = context.SharedMemory.DeclareCommonBlock(library.Project, typeof(Other), "BLK", 8);

        // Assert
        sut.Project.ShouldBeSameAs(TestProject.Value);
        again.ShouldBeSameAs(sut);
    }

    private static void StoreFortyOne(byte* block)
    {
        _runs++;
        _wasZero = *(long*)block == 0;
        *(int*)block = 41;
    }

    private static void AddTenRuns(byte* block) => _runs += 10;

    private static void StoreNothing(byte* block)
    {
    }

    private sealed class First;

    private sealed class Second;

    private sealed class Smaller;

    private sealed class Larger;

    private sealed class Other;

    private sealed class OwnLibrary(FortranContext context) : FortranLibrary(context), IFortranLibrary<OwnLibrary>
    {
        public override IFortranProject Project => TestProject.Value;

        public static OwnLibrary Create(FortranContext context) => new(context);
    }
}
