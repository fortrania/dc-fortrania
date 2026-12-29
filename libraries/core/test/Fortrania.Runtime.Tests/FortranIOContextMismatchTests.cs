using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// A statement that does not fit how its unit was opened. The status
/// values are the reference compiler's, each measured: 5001 where the
/// statement has what the unit cannot take, a format or none, or a record
/// number; 5003 where it lacks the record number direct access needs. A
/// format on the wrong side comes first.
/// </summary>
public unsafe class FortranIOContextMismatchTests
{
    [Theory]
    [InlineData("DIRECT", "UNFORMATTED", false, false, 5003)]
    [InlineData("DIRECT", "UNFORMATTED", true, true, 5001)]
    [InlineData("DIRECT", "UNFORMATTED", true, false, 5001)]
    [InlineData("DIRECT", "FORMATTED", false, true, 5001)]
    [InlineData("DIRECT", "FORMATTED", false, false, 5001)]
    [InlineData("DIRECT", "FORMATTED", true, false, 5003)]
    [InlineData("SEQUENTIAL", "FORMATTED", false, false, 5001)]
    [InlineData("SEQUENTIAL", "FORMATTED", true, true, 5001)]
    [InlineData("SEQUENTIAL", "FORMATTED", false, true, 5001)]
    [InlineData("SEQUENTIAL", "UNFORMATTED", true, false, 5001)]
    [InlineData("SEQUENTIAL", "UNFORMATTED", false, true, 5001)]
    [InlineData("SEQUENTIAL", "UNFORMATTED", true, true, 5001)]
    public void Write_WhenTheStatementDoesNotFitTheUnit_ShouldGiveTheReferenceCompilersNumber(string access, string form, bool hasFormat, bool hasRecord, int expected)
    {
        // Arrange
        using var io = Open(access, form);

        // Act
        var status = Run(io, hasFormat, hasRecord, isRead: false);

        // Assert
        status.ShouldBe(expected);
    }

    [Theory]
    [InlineData("DIRECT", "UNFORMATTED", false, false, 5003)]
    [InlineData("DIRECT", "UNFORMATTED", true, true, 5001)]
    [InlineData("DIRECT", "FORMATTED", false, true, 5001)]
    [InlineData("DIRECT", "FORMATTED", true, false, 5003)]
    [InlineData("SEQUENTIAL", "FORMATTED", false, false, 5001)]
    [InlineData("SEQUENTIAL", "UNFORMATTED", true, false, 5001)]
    public void Read_WhenTheStatementDoesNotFitTheUnit_ShouldGiveTheReferenceCompilersNumber(string access, string form, bool hasFormat, bool hasRecord, int expected)
    {
        // Arrange
        using var io = Open(access, form);

        // Act
        var status = Run(io, hasFormat, hasRecord, isRead: true);

        // Assert
        status.ShouldBe(expected);
    }

    [Fact]
    public void BeginListWrite_WhenTheUnitIsNotOneForTextInSequence_ShouldGiveTheNumberOfAFormattedStatement()
    {
        // Arrange
        using var direct = Open("DIRECT", "FORMATTED");
        using var unformatted = Open("SEQUENTIAL", "UNFORMATTED");

        // Act
        var writer1 = direct.BeginListWrite(Caller, 11);
        var onDirect = writer1.End();
        var writer2 = unformatted.BeginListWrite(Caller, 11);
        var onUnformatted = writer2.End();

        // Assert
        (onDirect, onUnformatted).ShouldBe((5003, 5001));
    }

    private static FortranIOContext Open(string access, string form)
    {
        var io = new FortranIOContext(TestFortran.CreateIO());
        io.Mount("memory", new MemoryStream(new byte[16]));
        var isDirect = access == "DIRECT";
        io.Open(Caller, 11, file: "memory"u8, access: System.Text.Encoding.ASCII.GetBytes(access), form: System.Text.Encoding.ASCII.GetBytes(form), recl: isDirect ? 8 : null).ShouldBe(0);
        return io;
    }

    // A statement with no items, begun and ended: the status it gives.
    private static int Run(FortranIOContext io, bool hasFormat, bool hasRecord, bool isRead) => (hasFormat, hasRecord, isRead) switch
    {
        (true, true, true) => io.BeginFormattedRead(Caller, 11, "(I2)"u8, record: 1).End(),
        (true, true, false) => io.BeginFormattedWrite(Caller, 11, "(I2)"u8, record: 1).End(),
        (true, false, true) => io.BeginFormattedRead(Caller, 11, "(I2)"u8).End(),
        (true, false, false) => io.BeginFormattedWrite(Caller, 11, "(I2)"u8).End(),
        (false, true, true) => io.BeginUnformattedRead(Caller, 11, record: 1).End(),
        (false, true, false) => io.BeginUnformattedWrite(Caller, 11, record: 1).End(),
        (false, false, true) => io.BeginUnformattedRead(Caller, 11).End(),
        _ => io.BeginUnformattedWrite(Caller, 11).End(),
    };
}
