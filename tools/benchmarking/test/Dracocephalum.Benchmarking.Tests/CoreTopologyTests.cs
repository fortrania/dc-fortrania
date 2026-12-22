using System.Buffers.Binary;
using Shouldly;

namespace Dracocephalum.Benchmarking.Tests;

public class CoreTopologyTests
{
    [Theory]
    [InlineData("2-3\n", new[] { 2, 3 })]
    [InlineData("2,10", new[] { 2, 10 })]
    [InlineData("5", new[] { 5 })]
    [InlineData("0-1,8-9", new[] { 0, 1, 8, 9 })]
    public void ParseList_OfAListAsLinuxWritesOne_ShouldGiveItsProcessors(string text, int[] expected)
    {
        // Act & Assert
        CoreTopology.ParseList(text).ShouldBe(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("two")]
    [InlineData("3-2")]
    [InlineData("1-2-3")]
    public void ParseList_WhenTheTextIsNoSuchList_ShouldGiveNothing(string text)
    {
        // Act & Assert
        CoreTopology.ParseList(text).ShouldBeNull();
    }

    [Fact]
    public void FindInWindowsRecords_ShouldGiveTheProcessorsOfTheCoreThatHasTheOneAsked()
    {
        // Arrange: three cores as the system writes them, of two threads each: 0 and 1, 2 and 3, 4 and 5.
        byte[] records = [.. MakeCore(0b000011), .. MakeCore(0b001100), .. MakeCore(0b110000)];

        // Act & Assert
        CoreTopology.FindInWindowsRecords(records, 2).ShouldBe([2, 3]);
        CoreTopology.FindInWindowsRecords(records, 5).ShouldBe([4, 5]);
        CoreTopology.FindInWindowsRecords(records, 6).ShouldBeNull();
    }

    [Fact]
    public void FindInWindowsRecords_WhenARecordsLengthIsNone_ShouldGiveNothingAndEnd()
    {
        // Arrange: a record that says it is of no length, which would otherwise be read for good.
        var records = new byte[48];

        // Act & Assert
        CoreTopology.FindInWindowsRecords(records, 0).ShouldBeNull();
    }

    [Fact]
    public void GetProcessorsOfCore_OfAProcessorOfThisMachine_ShouldHaveItAmongThem()
    {
        // Act
        var processors = CoreTopology.GetProcessorsOfCore(0);

        // Assert: whatever the system says, the processor is of its own core.
        processors.ShouldContain(0);
    }

    [Theory]
    [InlineData(0b11111111, new[] { 2, 3 }, 0b11110011)]
    [InlineData(0b00001100, new[] { 2, 3 }, 0)]
    [InlineData(0b11111111, new[] { 2 }, 0b11111011)]
    [InlineData(0b11111111, new[] { 70, -1 }, 0b11111111)]
    public void GetAffinityWithout_ShouldLeaveTheProcessorsThatAreOfNoOtherCore(long allowed, int[] ofCore, long expected)
    {
        // Act & Assert
        QuietCore.GetAffinityWithout(allowed, ofCore).ShouldBe(expected);
    }

    // A core's record: what it is of, its length, a byte of flags, another, twenty kept back, one group, its processors as bits, its number.
    private static byte[] MakeCore(ulong mask)
    {
        var record = new byte[48];
        BinaryPrimitives.WriteInt32LittleEndian(record, 0);
        BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(4), 48);
        record[8] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(30), 1);
        BinaryPrimitives.WriteUInt64LittleEndian(record.AsSpan(32), mask);
        return record;
    }
}
