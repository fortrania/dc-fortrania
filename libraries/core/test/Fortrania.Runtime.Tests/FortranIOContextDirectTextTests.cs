using System.Text;
using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// Text by record number. The bytes and the status values expected here
/// are the reference compiler's for the same statements, except where a
/// test says the runtime goes its own way.
/// </summary>
public unsafe class FortranIOContextDirectTextTests
{
    [Fact]
    public void BeginFormattedWrite_WhenRecordsAreWrittenByNumber_ShouldFillEachWithBlanksAndEndNoLine()
    {
        // Arrange
        using var stream = new MemoryStream();
        using var io = Open(stream);

        // Act
        var writer1 = io.BeginFormattedWrite(Caller, 11, "(I3)"u8, record: 3);
        writer1.Write(42);
        writer1.End().ShouldBe(0);
        Write(io, 1, "(A)", "ABCDEFGH").ShouldBe(0);
        var writer2 = io.BeginFormattedWrite(Caller, 11, "(I2,/,I2)"u8, record: 5);
        writer2.Write(11);
        writer2.Write(22);
        writer2.End().ShouldBe(0);
        var writer3 = io.BeginFormattedWrite(Caller, 11, "()"u8, record: 8);
        writer3.End().ShouldBe(0);

        // Assert: what the reference compiler's file holds, the records
        // never written zeros.
        Encoding.ASCII.GetString(stream.ToArray()).ShouldBe(
            "ABCDEFGH" + Zeros(8) + " 42     " + Zeros(8) + "11      " + "22      " + Zeros(8) + "        ");
    }

    [Fact]
    public void BeginFormattedRead_WhenARecordIsReadByNumber_ShouldTakeBlanksPastItsEndAndTheNextRecordAfterASlash()
    {
        // Arrange
        using var io = Open(new MemoryStream(Encoding.ASCII.GetBytes(" 42     " + "11      " + "22      " + "ABCDEFGH" + "12")));
        int first = -1, second = -1, third = -1, fourth = -1;
        byte* text = stackalloc byte[12];

        // Act
        var reader4 = io.BeginFormattedRead(Caller, 11, "(I6,I6)"u8, record: 1);
        reader4.Read(&first);
        reader4.Read(&second);
        var pastEnd = reader4.End();
        var reader5 = io.BeginFormattedRead(Caller, 11, "(I2,/,I2)"u8, record: 2);
        reader5.Read(&third);
        reader5.Read(&fourth);
        var slash = reader5.End();
        var reader6 = io.BeginFormattedRead(Caller, 11, "(A)"u8, record: 5);
        reader6.Read(text, 12);
        var cutShort = reader6.End();

        // Assert
        (pastEnd, first, second).ShouldBe((0, 42, 0));
        (slash, third, fourth).ShouldBe((0, 11, 22));
        cutShort.ShouldBe(0);
        Encoding.ASCII.GetString(text, 12).ShouldBe("12          ");
    }

    /// <summary>
    /// The reference compiler reads such zeros as the number 0; the runtime
    /// says they are no number, as it does of any other bytes that are none.
    /// </summary>
    [Fact]
    public void BeginFormattedRead_WhenARecordWasNeverWritten_ShouldGiveItsZerosAsTextAndRefuseThemAsANumber()
    {
        // Arrange
        using var io = Open(new MemoryStream(new byte[16]));
        int number = 7;
        byte* text = stackalloc byte[2];

        // Act
        var reader7 = io.BeginFormattedRead(Caller, 11, "(I2)"u8, record: 1);
        reader7.Read(&number);
        var asNumber = reader7.End();
        var reader8 = io.BeginFormattedRead(Caller, 11, "(A2)"u8, record: 2);
        reader8.Read(text, 2);
        var asText = reader8.End();

        // Assert
        (asNumber, number).ShouldBe((5010, 7));
        (asText, text[0], text[1]).ShouldBe((0, (byte)0, (byte)0));
    }

    [Theory]
    [InlineData(0, 5002)]
    [InlineData(-3, 5002)]
    [InlineData(4, 5002)]
    [InlineData(40, 5002)]
    public void BeginFormattedRead_WhenThereIsNoSuchRecord_ShouldSaySo(int record, int expected)
    {
        // Arrange
        using var io = Open(new MemoryStream(Encoding.ASCII.GetBytes("one     two     three   ")));
        int value = 7;

        // Act
        var reader9 = io.BeginFormattedRead(Caller, 11, "(I2)"u8, record);
        reader9.Read(&value);
        var status = reader9.End();

        // Assert
        status.ShouldBe(expected);
        value.ShouldBe(7);
    }

    /// <summary>
    /// The reference compiler gives status 0 for a slash that moves past
    /// the last record, and blanks for what is read there; the runtime
    /// says there is no such record, as it does for one named by number.
    /// </summary>
    [Fact]
    public void BeginFormattedRead_WhenASlashMovesPastTheLastRecord_ShouldSayThereIsNoSuchRecord()
    {
        // Arrange
        using var io = Open(new MemoryStream(Encoding.ASCII.GetBytes("11      ")));
        int first = 0, second = 7;

        // Act
        var reader10 = io.BeginFormattedRead(Caller, 11, "(I2,/,I2)"u8, record: 1);
        reader10.Read(&first);
        reader10.Read(&second);
        var status = reader10.End();

        // Assert
        (status, first, second).ShouldBe((5002, 11, 7));
    }

    [Fact]
    public void BeginFormattedWrite_WhenARecordIsLongerThanTheUnits_ShouldGiveTheEndOfTheRecordAndWriteNothingOfIt()
    {
        // Arrange
        using var stream = new MemoryStream();
        using var io = Open(stream);

        // Act
        var whole = Write(io, 1, "(A)", "ABCDEFGH");
        var tooLong = Write(io, 1, "(A)", "abcdefghi");
        var writer11 = io.BeginFormattedWrite(Caller, 11, "(I2,/,A)"u8, record: 2);
        writer11.Write(33);
        fixed (byte* text = "abcdefghi"u8)
        {
            writer11.Write(text, 9);
        }

        var secondTooLong = writer11.End();

        // Assert: the record before the slash is written, as the reference
        // compiler writes it; of the one too long it leaves a part, and
        // the runtime nothing.
        (whole, tooLong, secondTooLong).ShouldBe((0, -2, -2));
        Encoding.ASCII.GetString(stream.ToArray()).ShouldBe("ABCDEFGH" + "33      ");
    }

    [Fact]
    public void BeginFormattedWrite_WhenTheUnitIsNotOneForTextByRecord_ShouldRefuse()
    {
        // Arrange
        using var io = new FortranIOContext(TestFortran.CreateIO());
        io.Mount("text", new MemoryStream());
        io.Mount("records", new MemoryStream(new byte[16]));
        io.Mount("fixed", new ReadOnlyMemory<byte>(Encoding.ASCII.GetBytes("12      ")));
        io.Open(Caller, 11, file: "text"u8).ShouldBe(0);
        io.Open(Caller, 12, file: "records"u8, access: "DIRECT"u8, recl: 8).ShouldBe(0);
        io.Open(Caller, 13, file: "fixed"u8, access: "DIRECT"u8, form: "FORMATTED"u8, recl: 8).ShouldBe(0);
        int value = 0;

        // Act & Assert
        Write(io, 1, "(A)", "X", unit: 11).ShouldBe(5001);
        Write(io, 1, "(A)", "X", unit: 12).ShouldBe(5001);
        Write(io, 1, "(A)", "X", unit: 19).ShouldBe(5005);
        Write(io, 1, "(A)", "X", unit: 13).ShouldBe(13);
        var reader12 = io.BeginFormattedRead(Caller, 12, "(I2)"u8, record: 1);
        reader12.End().ShouldBe(5001);
        var reader13 = io.BeginFormattedRead(Caller, 13, "(I2)"u8, record: 1);
        reader13.Read(&value);
        reader13.End().ShouldBe(0);
        value.ShouldBe(12);
        io.CurrentRecord.ShouldBe(1);
    }

    private static FortranIOContext Open(MemoryStream stream)
    {
        var io = new FortranIOContext(TestFortran.CreateIO());
        io.Mount("memory", stream);
        io.Open(Caller, 11, file: "memory"u8, access: "DIRECT"u8, form: "FORMATTED"u8, recl: 8).ShouldBe(0);
        return io;
    }

    private static int Write(FortranIOContext io, int record, string format, string text, int unit = 11)
    {
        var bytes = Encoding.ASCII.GetBytes(text);
        var writer14 = io.BeginFormattedWrite(Caller, unit, Encoding.ASCII.GetBytes(format), record);
        fixed (byte* first = bytes)
        {
            writer14.Write(first, bytes.Length);
        }

        return writer14.End();
    }

    private static string Zeros(int count) => new('\0', count);
}
