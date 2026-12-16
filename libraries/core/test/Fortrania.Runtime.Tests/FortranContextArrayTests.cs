using Shouldly;

namespace Fortrania.Runtime.Tests;

public unsafe class FortranContextArrayTests
{
    [Fact]
    public void AllocateArray_WhenGivenBounds_ShouldTakeMemoryAndDescribeEachDimension()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        FortranArray2D<double> storage = default;
        var array = FortranArrayDescriptor.InitializeAllocatable<double>(&storage, 2);

        // Act
        context.AllocateArray(array, 1, 3, -1, 2);

        // Assert
        array->IsAllocated.ShouldBeTrue();
        array->Count.ShouldBe(12);
        (array->ElementSize, array->Version, array->Rank, array->Category).ShouldBe((8, FortranArrayDescriptor.Version, (byte)2, FortranArrayCategory.Allocatable));
        (storage.Dimension1.LowerBound, storage.Dimension1.Extent, storage.Dimension1.Stride).ShouldBe((1, 3, 8));
        (storage.Dimension2.LowerBound, storage.Dimension2.Extent, storage.Dimension2.Stride).ShouldBe((-1, 4, 24));
        (array->GetLowerBound(2), array->GetUpperBound(2)).ShouldBe((-1, 2));
        ((nint)storage.Descriptor.Address).ShouldBe((nint)array->Address);
        context.Heap.GetBytes(FortranHeapUsage.Allocated).ShouldBe(96);
    }

    [Fact]
    public void AllocateArray_WhenAnElementIsSeveralElementUnits_ShouldTakeThatManyBytesForEach()
    {
        // Arrange: text of length 3, whose element units are its bytes.
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        FortranArray2D<byte> storage = default;
        var array = FortranArrayDescriptor.InitializeAllocatable<byte>(&storage, 2, 3);

        // Act
        context.AllocateArray(array, 1, 2, 1, 2);

        // Assert
        (array->ElementSize, array->ElementUnitSize, array->ElementUnitCount, array->Count).ShouldBe((3, 1, 3, 4));
        (storage.Dimension1.Stride, storage.Dimension2.Stride).ShouldBe((3, 6));
        context.Heap.GetBytes(FortranHeapUsage.Allocated).ShouldBe(12);
    }

    [Fact]
    public void InitializeAllocatable_WhenAnElementIsOneElementUnit_ShouldTakeItsSizeFromTheType()
    {
        // Arrange
        FortranArray1D<double> storage = default;

        // Act
        var array = FortranArrayDescriptor.InitializeAllocatable<double>(&storage, 1);

        // Assert
        (array->ElementSize, array->ElementUnitSize, array->ElementUnitCount).ShouldBe((8, 8, 1));
    }

    [Fact]
    public void SizeOf_WhenTheRecordOfAnArrayIsLaidOut_ShouldBeNoMoreThanTheTranslatorSetsAsideForOneThatIsKept()
    {
        // The translator sets aside 24 bytes and 24 for each dimension for
        // the record of an allocatable array that is kept between calls
        // (RecordBytes and DimensionBytes in UnitEmitter.Allocatables):
        // exactly the size in a process of 64 bits, and more than enough in
        // one of 32. A field added to the record has to grow them.
        int[] sizes =
        [
            sizeof(FortranArray1D<double>), sizeof(FortranArray2D<double>), sizeof(FortranArray3D<double>), sizeof(FortranArray4D<double>),
            sizeof(FortranArray5D<double>), sizeof(FortranArray6D<double>), sizeof(FortranArray7D<double>),
        ];

        foreach (var (index, size) in sizes.Index())
        {
            var setAside = 24 + (24 * (index + 1));
            if (sizeof(nint) == 8)
            {
                size.ShouldBe(setAside);
            }
            else
            {
                size.ShouldBeLessThanOrEqualTo(setAside);
            }
        }
    }

    [Fact]
    public void TryAllocateArray_WhenTheArrayIsAllocatedAlready_ShouldGiveTheReferenceCompilersStatusAndLeaveItAsItWas()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        FortranArray1D<int> storage = default;
        var array = FortranArrayDescriptor.InitializeAllocatable<int>(&storage, 1);
        context.AllocateArray(array, 1, 5);
        var address = (nint)array->Address;

        // Act
        var status = context.TryAllocateArray(array, 1, 9);

        // Assert
        status.ShouldBe(5014);
        ((nint)array->Address, array->GetUpperBound(1)).ShouldBe((address, 5));
        Should.Throw<FortranAllocationException>(() => Allocate(context, array, 9)).Status.ShouldBe(5014);
    }

    [Fact]
    public void TryAllocateArray_WhenTheMemoryIsNotToBeHad_ShouldGiveTheReferenceCompilersStatus()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        FortranArray3D<double> storage = default;
        var array = FortranArrayDescriptor.InitializeAllocatable<double>(&storage, 3);

        // Act
        var status = context.TryAllocateArray(array, 1, int.MaxValue, 1, int.MaxValue, 1, int.MaxValue);

        // Assert
        status.ShouldBe(5020);
        array->IsAllocated.ShouldBeFalse();
    }

    [Fact]
    public void AllocateArray_WhenADimensionHasNoElements_ShouldBeAllocatedWithNone()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        FortranArray1D<float> storage = default;
        var array = FortranArrayDescriptor.InitializeAllocatable<float>(&storage, 1);

        // Act
        context.AllocateArray(array, 5, 2);

        // Assert
        array->IsAllocated.ShouldBeTrue();
        (array->Count, array->GetLowerBound(1), array->GetUpperBound(1)).ShouldBe((0, 1, 0));
    }

    [Fact]
    public void DeallocateArray_WhenCalledTwice_ShouldGiveTheMemoryBackOnceAndThenFail()
    {
        // Arrange
        using var context = new FortranContext(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
        FortranArray1D<int> storage = default;
        var array = FortranArrayDescriptor.InitializeAllocatable<int>(&storage, 1);
        context.AllocateArray(array, 1, 5);

        // Act
        var first = context.TryDeallocateArray(array);
        var second = context.TryDeallocateArray(array);

        // Assert
        (first, second).ShouldBe((0, 1));
        array->IsAllocated.ShouldBeFalse();
        context.Heap.GetBytes(FortranHeapUsage.Allocated).ShouldBe(0);
        Should.Throw<FortranAllocationException>(() => context.DeallocateArray(array)).Status.ShouldBe(1);
        Should.NotThrow(() => context.ReleaseArray(array));
    }

    [Fact]
    public void Layout_ShouldBeAHeaderOfThreeWordsAndThreeWordsForEachDimension()
    {
        // Act & Assert
        sizeof(FortranArrayDescriptor<double>).ShouldBe(3 * sizeof(nint));
        sizeof(FortranArrayDimension).ShouldBe(3 * sizeof(nint));
        sizeof(FortranArray1D<double>).ShouldBe(6 * sizeof(nint));
        sizeof(FortranArray7D<double>).ShouldBe(24 * sizeof(nint));
    }

    private static void Allocate(FortranContext context, FortranArrayDescriptor<int>* array, int upper) => context.AllocateArray(array, 1, upper);
}
