using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Unformatted files of the other byte order. The bytes expected here are
/// the reference compiler's for the same statements with
/// <c>CONVERT='BIG_ENDIAN'</c>. A test that means the machine's order, or
/// the other one, says so, and holds on a machine of either.
/// </summary>
public unsafe class FortranIOContextByteOrderTests
{
    // What the reference compiler writes, most significant byte first, for
    // WRITE (u) 42, D, 'ABC', H, 2.5, .TRUE. with D of 1.5 and -2.25 and H
    // two integers of two bytes, 258 and -2, and then WRITE (u).
    private static readonly byte[] Reference =
    [
        0, 0, 0, 0x23,
        0, 0, 0, 0x2a,
        0x3f, 0xf8, 0, 0, 0, 0, 0, 0,
        0xc0, 0x02, 0, 0, 0, 0, 0, 0,
        (byte)'A', (byte)'B', (byte)'C',
        0x01, 0x02, 0xff, 0xfe,
        0x40, 0x20, 0, 0,
        0, 0, 0, 1,
        0, 0, 0, 0x23,
        0, 0, 0, 0, 0, 0, 0, 0,
    ];

    [Fact]
    public void BeginUnformattedWrite_WhenTheFileIsOfTheOtherOrder_ShouldTurnEachNumberAndTheCountsRoundAndLeaveText()
    {
        // Arrange
        using var stream = new MemoryStream();
        using var io = Open(stream, convert: "BIG_ENDIAN");
        var number = 42;
        double* values = stackalloc double[] { 1.5, -2.25 };
        short* halves = stackalloc short[] { 258, -2 };
        var real = 2.5f;
        var logical = 1;

        // Act
        var writer1 = io.BeginUnformattedWrite(Caller, 11);
        writer1.Write(&number, 4, 4);
        writer1.Write(values, 16, 8);
        fixed (byte* text = "ABC"u8)
        {
            writer1.Write(text, 3, 1);
        }

        writer1.Write(halves, 4, 2);
        writer1.Write(&real, 4, 4);
        writer1.Write(&logical, 4, 4);
        var first = writer1.End();
        var writer2 = io.BeginUnformattedWrite(Caller, 11);
        var second = writer2.End();

        // Assert
        (first, second).ShouldBe((0, 0));
        stream.ToArray().ShouldBe(Reference);
        (number, values[0], halves[0]).ShouldBe((42, 1.5, (short)258));
    }

    [Fact]
    public void BeginUnformattedRead_WhenTheFileIsOfTheOtherOrder_ShouldGiveItsNumbersAndStepBackByItsCounts()
    {
        // Arrange
        using var io = Open(new MemoryStream(Reference.ToArray()), convert: "big_endian");
        int number = 0, again = 0, logical = 0;
        double* values = stackalloc double[2];
        byte* text = stackalloc byte[3];
        short* halves = stackalloc short[2];
        float real = 0;

        // Act
        var reader3 = io.BeginUnformattedRead(Caller, 11);
        reader3.Read(&number, 4, 4);
        reader3.Read(values, 16, 8);
        reader3.Read(text, 3, 1);
        reader3.Read(halves, 4, 2);
        reader3.Read(&real, 4, 4);
        reader3.Read(&logical, 4, 4);
        var read = reader3.End();
        var reader4 = io.BeginUnformattedRead(Caller, 11);
        var empty = reader4.End();
        io.Backspace(Caller, 11).ShouldBe(0);
        io.Backspace(Caller, 11).ShouldBe(0);
        var reader5 = io.BeginUnformattedRead(Caller, 11);
        reader5.Read(&again, 4, 4);
        var reread = reader5.End();

        // Assert
        (read, empty, reread).ShouldBe((0, 0, 0));
        (number, values[0], values[1], real, logical, again).ShouldBe((42, 1.5, -2.25, 2.5f, 1, 42));
        (halves[0], halves[1]).ShouldBe(((short)258, (short)-2));
        new ReadOnlySpan<byte>(text, 3).ToArray().ShouldBe("ABC"u8.ToArray());
    }

    [Fact]
    public void BeginUnformattedRead_WhenARecordByNumberIsOneItemOrSeveral_ShouldTurnEachRoundOnce()
    {
        // Arrange: what the reference compiler writes for a record of 16
        // bytes, 42, 1.5 and 'ABC', with CONVERT='SWAP', on a machine that
        // puts the least significant byte first, and turned round on one
        // that does not.
        byte[] mostFirst = [0, 0, 0, 0x2a, 0x3f, 0xf8, 0, 0, 0, 0, 0, 0, (byte)'A', (byte)'B', (byte)'C', 0];
        var record = MachineBytes.IsBigEndian ? MachineBytes.Swapped(mostFirst, 4, 8, 1, 1, 1, 1) : mostFirst;
        using var stream = new MemoryStream();
        using var io = new FortranIOContext(TestFortran.CreateIO());
        io.Mount("memory", stream);
        io.Open(Caller, 11, file: "memory"u8, access: "DIRECT"u8, recl: 16, convert: "SWAP"u8).ShouldBe(0);
        var number = 42;
        var value = 1.5;
        int readNumber = 0;
        double readValue = 0;
        int* whole = stackalloc int[4];

        // Act
        var writer6 = io.BeginUnformattedWrite(Caller, 11, record: 1);
        writer6.Write(&number, 4, 4);
        writer6.Write(&value, 8, 8);
        fixed (byte* text = "ABC"u8)
        {
            writer6.Write(text, 3, 1);
        }

        writer6.End().ShouldBe(0);
        var reader7 = io.BeginUnformattedRead(Caller, 11, record: 1);
        reader7.Read(&readNumber, 4, 4);
        reader7.Read(&readValue, 8, 8);
        reader7.End().ShouldBe(0);
        var reader8 = io.BeginUnformattedRead(Caller, 11, record: 1);
        reader8.Read(whole, 16, 4);
        reader8.End().ShouldBe(0);

        // Assert
        stream.ToArray().ShouldBe(record);
        (readNumber, readValue, whole[0]).ShouldBe((42, 1.5, 42));
    }

    [Theory]
    [InlineData(FortranByteOrder.BigEndian, "LITTLE_ENDIAN", FortranByteOrder.LittleEndian, FortranByteOrder.LittleEndian, "big")]
    [InlineData(FortranByteOrder.LittleEndian, "BIG_ENDIAN", FortranByteOrder.BigEndian, FortranByteOrder.BigEndian, "little")]
    [InlineData(FortranByteOrder.Default, "BIG_ENDIAN", FortranByteOrder.LittleEndian, FortranByteOrder.LittleEndian, "big")]
    [InlineData(FortranByteOrder.Default, "SWAP", FortranByteOrder.LittleEndian, FortranByteOrder.LittleEndian, "other")]
    [InlineData(FortranByteOrder.Default, "NATIVE", FortranByteOrder.BigEndian, FortranByteOrder.BigEndian, "machine")]
    [InlineData(FortranByteOrder.Default, "", FortranByteOrder.BigEndian, FortranByteOrder.LittleEndian, "big")]
    [InlineData(FortranByteOrder.Default, "", FortranByteOrder.LittleEndian, FortranByteOrder.BigEndian, "little")]
    [InlineData(FortranByteOrder.Default, "", FortranByteOrder.Default, FortranByteOrder.BigEndian, "big")]
    [InlineData(FortranByteOrder.Default, "", FortranByteOrder.Default, FortranByteOrder.Default, "machine")]
    public void Open_WhenSeveralSayAByteOrder_ShouldTakeTheFilesThenTheStatementsThenTheContextsThenTheSharedOne(
        FortranByteOrder ofFile, string convert, FortranByteOrder ofContext, FortranByteOrder ofShared, string written)
    {
        // Arrange
        var provider = new OrderedFileProvider(ofFile);
        using var io = new FortranIOContext(TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(OrderedFileProvider), ByteOrder = ofShared }, providers: [provider])) { ByteOrder = ofContext };
        io.Open(Caller, 11, file: "file"u8, form: "UNFORMATTED"u8, convert: System.Text.Encoding.ASCII.GetBytes(convert)).ShouldBe(0);
        var number = 1;

        // Act
        var writer9 = io.BeginUnformattedWrite(Caller, 11);
        writer9.Write(&number, 4, 4);
        writer9.End().ShouldBe(0);

        // Assert
        var order = written switch
        {
            "big" => FortranByteOrder.BigEndian,
            "little" => FortranByteOrder.LittleEndian,
            "machine" => MachineBytes.Machine,
            _ => MachineBytes.Other,
        };
        provider.Stream.ToArray().ShouldBe(order == FortranByteOrder.BigEndian ? [0, 0, 0, 4, 0, 0, 0, 1, 0, 0, 0, 4] : [4, 0, 0, 0, 1, 0, 0, 0, 4, 0, 0, 0]);
        provider.Asked.ShouldBe(convert switch
        {
            "BIG_ENDIAN" => FortranByteOrder.BigEndian,
            "LITTLE_ENDIAN" => FortranByteOrder.LittleEndian,
            "SWAP" => MachineBytes.Other,
            "NATIVE" => MachineBytes.Machine,
            _ => FortranByteOrder.Default,
        });
    }

    /// <summary>
    /// The reference compiler stops the program for a value of
    /// <c>CONVERT</c> it does not know, whether or not the statement asks
    /// for its status; the runtime gives the status of any other value it
    /// does not know.
    /// </summary>
    [Fact]
    public void Open_WhenConvertIsNoOrderOrComesTooLate_ShouldRefuseTheOneAndPassOverTheOther()
    {
        // Arrange
        using var stream = new MemoryStream();
        using var io = new FortranIOContext(TestFortran.CreateIO());
        io.Mount("memory", stream);
        io.Mount("text", new MemoryStream());
        var number = 1;

        // Act
        var unknown = io.Open(Caller, 11, file: "memory"u8, form: "UNFORMATTED"u8, convert: "MIDDLE"u8);
        var opened = io.Open(Caller, 11, file: "memory"u8, form: "UNFORMATTED"u8, convert: "BIG_ENDIAN"u8);
        var again = io.Open(Caller, 11, file: "memory"u8, convert: "LITTLE_ENDIAN"u8);
        var writer10 = io.BeginUnformattedWrite(Caller, 11);
        writer10.Write(&number, 4, 4);
        writer10.End().ShouldBe(0);
        var asText = io.Open(Caller, 12, file: "text"u8, convert: "BIG_ENDIAN"u8);
        var writer11 = io.BeginFormattedWrite(Caller, 12, "(I2)"u8);
        writer11.Write(42);
        writer11.End().ShouldBe(0);

        // Assert: the unit keeps the order it was opened with, as with the
        // reference compiler, and text has none.
        (unknown, opened, again, asText).ShouldBe((5002, 0, 0, 0));
        stream.ToArray().ShouldBe([0, 0, 0, 4, 0, 0, 0, 1, 0, 0, 0, 4]);
    }

    /// <summary>
    /// The reference compiler reads what there is of such a record, and
    /// fails only an item past the file's end; the runtime fetches a record
    /// whole and so fails the first item, with the same number.
    /// </summary>
    [Fact]
    public void BeginUnformattedRead_WhenAFileOfTheOtherOrderIsReadAsTheMachines_ShouldSayTheFileIsCutShortAndFetchNothing()
    {
        // Arrange: the reference compiler's file in the order the machine
        // does not put numbers in, whose first count reads as 587,202,560.
        var other = MachineBytes.IsBigEndian ? MachineBytes.Swapped(Reference, 4, 4, 8, 8, 1, 1, 1, 2, 2, 4, 4, 4, 4, 4) : Reference;
        using var io = Open(new MemoryStream(other.ToArray()), convert: string.Empty);
        int number = 7;

        // Act
        var reader12 = io.BeginUnformattedRead(Caller, 11);
        reader12.Read(&number, 4, 4);
        var status = reader12.End();

        // Assert
        (status, number).ShouldBe((5017, 7));
        io.LastError!.ShouldContain("other byte order");
    }

    [Fact]
    public void Put_WhenAnItemsPartsAreOfAnUnusualSize_ShouldTurnEachRoundAllTheSame()
    {
        // Arrange
        using var stream = new MemoryStream();
        using var io = Open(stream, convert: "SWAP");
        byte* parts = stackalloc byte[] { 1, 2, 3, 4, 5, 6 };

        // Act
        var writer13 = io.BeginUnformattedWrite(Caller, 11);
        writer13.Write(parts, 6, 3);
        writer13.End().ShouldBe(0);

        // Assert
        stream.ToArray().AsSpan(4, 6).ToArray().ShouldBe([3, 2, 1, 6, 5, 4]);
    }

    [Fact]
    public void ByteOrder_WhenAFileIsPutAroundAnother_ShouldBeTheInnerOnesAndAContextsItsOptions()
    {
        // Arrange
        using var inner = new StreamFile(new MemoryStream()) { ByteOrder = FortranByteOrder.BigEndian };

        // Act
        using var outer = new Wrapper(inner);
        using var context = new FortranContext(new FortranContextOptions { ByteOrder = FortranByteOrder.BigEndian }, FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());

        // Assert
        outer.ByteOrder.ShouldBe(FortranByteOrder.BigEndian);
        context.IO.ByteOrder.ShouldBe(FortranByteOrder.BigEndian);
        TestFortran.CreateIO().ByteOrder.ShouldBe(FortranByteOrder.Default);
    }

    private static FortranIOContext Open(MemoryStream stream, string convert)
    {
        var io = new FortranIOContext(TestFortran.CreateIO());
        io.Mount("memory", stream);
        io.Open(Caller, 11, file: "memory"u8, form: "UNFORMATTED"u8, convert: System.Text.Encoding.ASCII.GetBytes(convert)).ShouldBe(0);
        return io;
    }

    private sealed class Wrapper(FortranFile inner) : DelegatingFortranFile(inner);

    // Gives one file, over a stream a test can look into, that says the
    // byte order it was told to, and remembers the order it was asked for.
    private sealed class OrderedFileProvider(FortranByteOrder order) : IFortranFileProvider
    {
        public MemoryStream Stream { get; } = new();

        public FortranByteOrder Asked { get; private set; }

        public bool Exists(in FortranFileRequest request) => true;

        public FortranFileIdentity Identify(in FortranFileRequest request) => new(request.Name);

        public FortranFile Open(in FortranFileRequest request)
        {
            Asked = request.ByteOrder;
            return new StreamFile(Stream, leaveOpen: true) { ByteOrder = order };
        }

        public void Delete(in FortranFileRequest request)
        {
        }
    }
}
