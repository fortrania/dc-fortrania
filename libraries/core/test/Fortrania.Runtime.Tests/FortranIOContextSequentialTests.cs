using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Unformatted records in sequence. The bytes and the status values
/// expected here are the reference compiler's for the same statements on a
/// machine of this byte order, except where a test says the runtime goes
/// its own way.
/// </summary>
public unsafe class FortranIOContextSequentialTests
{
    // What the reference compiler writes for WRITE (u) 42, D, 'HELLO' with
    // D of 1.5, -2.25 and 3, then WRITE (u), then WRITE (u) 7: each record
    // between two counts of its bytes, every number in the machine's order.
    private static readonly byte[] Reference = MachineBytes.Of(33, 42, 1.5, -2.25, 3.0, "HELLO", 33, 0, 0, 4, 7, 4);

    [Fact]
    public void BeginUnformattedWrite_WhenRecordsAreWrittenInSequence_ShouldLayThemOutAsTheReferenceCompilerDoes()
    {
        // Arrange
        using var stream = new MemoryStream();
        using var io = Open(stream);
        var number = 42;
        double* values = stackalloc double[] { 1.5, -2.25, 3 };
        var seven = 7;

        // Act
        var writer1 = io.BeginUnformattedWrite(Caller, 11);
        writer1.Write(&number, 4, 4);
        writer1.Write(values, 24, 8);
        fixed (byte* text = "HELLO"u8)
        {
            writer1.Write(text, 5, 1);
        }

        var first = writer1.End();
        var writer2 = io.BeginUnformattedWrite(Caller, 11);
        var second = writer2.End();
        var writer3 = io.BeginUnformattedWrite(Caller, 11);
        writer3.Write(&seven, 4, 4);
        var third = writer3.End();

        // Assert
        (first, second, third).ShouldBe((0, 0, 0));
        stream.ToArray().ShouldBe(Reference);
    }

    [Fact]
    public void BeginUnformattedRead_WhenAFileOfTheReferenceCompilersIsRead_ShouldGiveItsItemsAndItsStatuses()
    {
        // Arrange
        using var io = Open(new MemoryStream(Reference.ToArray()));
        int number = 0, other = 0, again = 0;
        double* values = stackalloc double[3];
        byte* text = stackalloc byte[5];

        // Act
        var reader4 = io.BeginUnformattedRead(Caller, 11);
        reader4.Read(&number, 4, 4);
        reader4.Read(values, 24, 8);
        reader4.Read(text, 5, 1);
        var whole = reader4.End();
        var pastEmpty = Read(io, &other, 4);
        var reader5 = io.BeginUnformattedRead(Caller, 11);
        reader5.Read(&other, 4, 4);
        reader5.Read(&again, 4, 4);
        var pastShort = reader5.End();
        var atEnd = Read(io, &again, 4);
        var afterEnd = Read(io, &again, 4);
        var backOverEnd = io.Backspace(Caller, 11);
        var back = io.Backspace(Caller, 11);
        var reread = Read(io, &again, 4);

        // Assert
        whole.ShouldBe(0);
        (number, values[0], values[1], values[2]).ShouldBe((42, 1.5, -2.25, 3.0));
        new ReadOnlySpan<byte>(text, 5).ToArray().ShouldBe("HELLO"u8.ToArray());
        (pastEmpty, pastShort, other).ShouldBe((5016, 5016, 7));
        (atEnd, afterEnd, backOverEnd, back).ShouldBe((-1, 5008, 0, 0));
        (reread, again).ShouldBe((0, 7));
    }

    [Fact]
    public void BeginUnformattedRead_WhenItemsTakeLessThanTheRecord_ShouldPassOverTheRestAndSkipARecordWithNoItem()
    {
        // Arrange
        using var io = Open(new MemoryStream(Reference.ToArray()));
        int first = 0, last = 0;

        // Act
        var partial = Read(io, &first, 4);
        var reader6 = io.BeginUnformattedRead(Caller, 11);
        var skipped = reader6.End();
        var third = Read(io, &last, 4);

        // Assert
        (partial, skipped, third).ShouldBe((0, 0, 0));
        (first, last).ShouldBe((42, 7));
    }

    [Fact]
    public void BeginUnformattedWrite_WhenWrittenInTheMiddle_ShouldMakeTheRecordTheLastOfTheFile()
    {
        // Arrange
        var stream = new MemoryStream();
        stream.Write(Reference);
        using var io = Open(stream);
        int value = 99, read = 0;

        // Act
        var reader7 = io.BeginUnformattedRead(Caller, 11);
        reader7.End().ShouldBe(0);
        var writer8 = io.BeginUnformattedWrite(Caller, 11);
        writer8.Write(&value, 4, 4);
        var written = writer8.End();
        var afterWrite = Read(io, &read, 4);
        var backOverEnd = io.Backspace(Caller, 11);
        var stillAtEnd = Read(io, &read, 4);
        io.Backspace(Caller, 11).ShouldBe(0);
        io.Backspace(Caller, 11).ShouldBe(0);
        var reread = Read(io, &read, 4);
        io.Close(Caller, 11).ShouldBe(0);

        // Assert
        (written, afterWrite, backOverEnd, stillAtEnd).ShouldBe((0, -1, 0, -1));
        (reread, read).ShouldBe((0, 99));
        stream.ToArray().ShouldBe([.. Reference.AsSpan(0, 41), .. MachineBytes.Of(4, 99, 4)]);
    }

    [Fact]
    public void BeginUnformattedWrite_WhenARecordIsLong_ShouldGrowWithItsItemsAndReadBackWholeOrInParts()
    {
        // Arrange
        using var stream = new MemoryStream();
        using var io = Open(stream);
        var items = new long[1000];
        for (var index = 0; index < items.Length; index++)
        {
            items[index] = index * 3L;
        }

        var whole = new long[10_000];
        var parts = new long[10_000];

        // Act
        var writer9 = io.BeginUnformattedWrite(Caller, 11);
        fixed (long* source = items)
        {
            for (var round = 0; round < 10; round++)
            {
                writer9.Write(source, 8000, 8);
            }
        }

        var written = writer9.End();
        io.Rewind(Caller, 11).ShouldBe(0);
        int readWhole, readParts;
        fixed (long* target = whole)
        {
            readWhole = Read(io, target, 80_000);
        }

        io.Backspace(Caller, 11).ShouldBe(0);
        fixed (long* target = parts)
        {
            var reader10 = io.BeginUnformattedRead(Caller, 11);
            reader10.Read(target, 8, 8);
            reader10.Read(target + 1, 79_992, 8);
            readParts = reader10.End();
        }

        // Assert
        (written, readWhole, readParts).ShouldBe((0, 0, 0));
        stream.Length.ShouldBe(80_008);
        whole.AsSpan(9000).ToArray().ShouldBe(items);
        parts.ShouldBe(whole);
    }

    [Theory]
    [InlineData(false, 5017)]
    [InlineData(true, 5009)]
    public void BeginUnformattedRead_WhenTheFileIsCutShort_ShouldSaySoAsTheReferenceCompilerDoes(bool inTheCount, int expected)
    {
        // Arrange: a record of eight bytes of which four are there, or half
        // of a count.
        using var io = Open(new MemoryStream(inTheCount ? [4, 0] : MachineBytes.Of(8, 1)));
        long value = 0;

        // Act
        var status = Read(io, &value, 8);

        // Assert
        status.ShouldBe(expected);
    }

    /// <summary>
    /// The reference compiler reads such a record as a piece of one of two
    /// gigabytes or more, and gives the operating system's number when it
    /// steps back over a count that cannot be right; the runtime gives the
    /// number of a file that is not laid out as it should be for both.
    /// </summary>
    [Fact]
    public void BeginUnformattedRead_WhenACountCannotBeOne_ShouldRefuseTheReadAndTheStepBack()
    {
        // Arrange
        using var negative = Open(new MemoryStream(MachineBytes.Of(-4, 1, -4)));
        using var wrongAfter = Open(new MemoryStream(MachineBytes.Of(4, 5, 9)));
        int value = 0;

        // Act
        var read = Read(negative, &value, 4);
        var forward = Read(wrongAfter, &value, 4);
        var back = wrongAfter.Backspace(Caller, 11);

        // Assert
        (read, forward, value, back).ShouldBe((5009, 0, 5, 5009));
    }

    [Fact]
    public void BeginUnformattedRead_WhenTheUnitIsNotOneForRecordsInSequence_ShouldRefuse()
    {
        // Arrange
        using var io = new FortranIOContext(TestFortran.CreateIO());
        io.Mount("direct", new MemoryStream(new byte[16]));
        io.Mount("text", new MemoryStream());
        io.Mount("fixed", new ReadOnlyMemory<byte>(Reference));
        io.Open(Caller, 11, file: "direct"u8, access: "DIRECT"u8, recl: 16).ShouldBe(0);
        io.Open(Caller, 12, file: "text"u8).ShouldBe(0);
        io.Open(Caller, 13, file: "fixed"u8, form: "UNFORMATTED"u8).ShouldBe(0);
        int value = 0;

        // Act & Assert
        Read(io, &value, 4, unit: 11).ShouldBe(5003);
        Read(io, &value, 4, unit: 12).ShouldBe(5001);
        Read(io, &value, 4, unit: 19).ShouldBe(5005);
        var writer11 = io.BeginUnformattedWrite(Caller, 12);
        writer11.End().ShouldBe(5001);
        var writer12 = io.BeginUnformattedWrite(Caller, 13);
        writer12.Write(&value, 4, 4);
        writer12.End().ShouldBe(13);
        Read(io, &value, 4, unit: 13).ShouldBe(0);
        value.ShouldBe(42);
    }

    private static FortranIOContext Open(MemoryStream stream)
    {
        var io = new FortranIOContext(TestFortran.CreateIO());
        io.Mount("memory", stream);
        io.Open(Caller, 11, file: "memory"u8, form: "UNFORMATTED"u8).ShouldBe(0);
        return io;
    }

    private static int Read(FortranIOContext io, void* address, int bytes, int unit = 11)
    {
        var reader13 = io.BeginUnformattedRead(Caller, unit);
        reader13.Read(address, bytes, 1);
        return reader13.End();
    }
}
