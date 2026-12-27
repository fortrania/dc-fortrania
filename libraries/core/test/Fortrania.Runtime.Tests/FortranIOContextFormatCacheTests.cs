using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The formats a context keeps as read, and what a formatted statement
/// takes of memory: nothing once its format is kept, whether the format
/// has groups or a procedure uses several formats in turn.
/// </summary>
public unsafe class FortranIOContextFormatCacheTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(8)]
    public void BeginFormattedWrite_WhenFormatsAreUsedInTurn_ShouldWriteEachByItsOwnHoweverManyAreKept(int kept)
    {
        // Arrange
        using var output = new StringWriter();
        using var io = new FortranIOContext(TestFortran.CreateIO()) { Output = output, NewLine = "\n", FormatCacheSize = kept };

        // Act
        for (var turn = 0; turn < 3; turn++)
        {
            var first = io.BeginFormattedWrite(Caller, 6, "(I3)"u8);
            first.Write(turn);
            first.End().ShouldBe(0);
            var second = io.BeginFormattedWrite(Caller, 6, "(2(I2,1X))"u8);
            second.Write(turn);
            second.Write(turn + 1);
            second.End().ShouldBe(0);
            var third = io.BeginFormattedWrite(Caller, 6, "('<',I1,'>')"u8);
            third.Write(turn);
            third.End().ShouldBe(0);
        }

        // Assert
        output.ToString().ShouldBe("  0\n 0  1\n<0>\n  1\n 1  2\n<1>\n  2\n 2  3\n<2>\n");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void FormatCacheSize_WhenNegative_ShouldRefuseIt(int kept)
    {
        // Arrange
        using var io = new FortranIOContext(TestFortran.CreateIO());

        // Act & Assert
        Should.Throw<ArgumentOutOfRangeException>(() => io.FormatCacheSize = kept);
    }

    [Fact]
    public void BeginFormattedWrite_WhenItsFormatIsKept_ShouldTakeNoMemoryForAStatement()
    {
        // Arrange: a format with a group, and two formats in turn, each
        // run until what it needs is kept.
        using var io = new FortranIOContext(TestFortran.CreateIO()) { Output = TextWriter.Null };
        const int Statements = 2000;
        Run(io, Statements);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        Run(io, Statements);
        var taken = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert: less than a byte for a statement, so that a format read
        // again, or an object made for one, shows.
        taken.ShouldBeLessThan(Statements);
    }

    private static void Run(FortranIOContext io, int statements)
    {
        for (var turn = 0; turn < statements; turn++)
        {
            var writer = (turn & 1) == 0
                ? io.BeginFormattedWrite(Caller, 6, "(2(I4,1X),F8.2)"u8)
                : io.BeginFormattedWrite(Caller, 6, "(I6,1X,I6,F10.3)"u8);
            writer.Write(turn);
            writer.Write(turn + 1);
            writer.Write(1.5);
            writer.End();
        }
    }
}
