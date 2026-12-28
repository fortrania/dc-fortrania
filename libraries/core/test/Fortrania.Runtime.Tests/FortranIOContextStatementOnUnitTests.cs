using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// A statement on a unit that has one not ended: refused with the
/// reference compiler's status while a call scope is
/// open, with the outer statement going on; and a unit whose statement
/// was left unfinished, by an exception that ended its scope, taking the
/// next statement as if nothing had been.
/// </summary>
public unsafe class FortranIOContextStatementOnUnitTests
{
    private const int UnitHasActiveTransfer = 5021;

    [Fact]
    public void BeginFormattedWrite_WhenTheUnitHasAStatementNotEnded_ShouldRefuseItAndLetTheOuterOneGoOn()
    {
        // Arrange
        using var output = new StringWriter();
        using var io = new FortranIOContext(TestFortran.CreateIO()) { Output = output, NewLine = "\n" };
        io.EnterCallScope();

        // Act: the outer statement's list calls what writes to the unit.
        var outer = io.BeginFormattedWrite(Caller, 6, "('outer',2I3)"u8);
        outer.Write(1);
        var inner = io.BeginFormattedWrite(Caller, 6, "('inner',I3)"u8);
        inner.Write(9);
        var refused = inner.End();
        var why = io.LastError;
        outer.Write(2);
        var status = outer.End();
        io.LeaveCallScope();

        // Assert
        refused.ShouldBe(UnitHasActiveTransfer);
        why.ShouldBe("Unit 6 has a statement that is not ended, and cannot be given another.");
        status.ShouldBe(0);
        output.ToString().ShouldBe("outer  1  2\n");
    }

    [Fact]
    public void BeginFormattedWrite_WhenAnotherUnitHasTheStatement_ShouldWrite()
    {
        // Arrange
        using var output = new StringWriter();
        using var error = new StringWriter();
        using var io = new FortranIOContext(TestFortran.CreateIO()) { Output = output, Error = error, NewLine = "\n" };
        io.EnterCallScope();

        // Act
        var outer = io.BeginFormattedWrite(Caller, 6, "('outer',I3)"u8);
        var inner = io.BeginFormattedWrite(Caller, 0, "('inner',I3)"u8);
        inner.Write(1);
        inner.End().ShouldBe(0);
        outer.Write(2);
        outer.End().ShouldBe(0);
        io.LeaveCallScope();

        // Assert
        output.ToString().ShouldBe("outer  2\n");
        error.ToString().ShouldBe("inner  1\n");
    }

    [Fact]
    public void BeginFormattedWrite_WhenAStatementWasLeftUnfinishedByAStatementScopeThatEnded_ShouldWrite()
    {
        // Arrange: a statement begun and never ended, as where an
        // exception passes through it and through the scope it began under.
        using var output = new StringWriter();
        using var io = new FortranIOContext(TestFortran.CreateIO()) { Output = output, NewLine = "\n" };
        io.EnterCallScope();
        var left = io.BeginFormattedWrite(Caller, 6, "('left',I3)"u8);
        left.Write(1);
        io.LeaveCallScope();

        // Act
        io.EnterCallScope();
        var next = io.BeginFormattedWrite(Caller, 6, "('next',I3)"u8);
        next.Write(2);
        var status = next.End();
        io.LeaveCallScope();

        // Assert
        status.ShouldBe(0);
        output.ToString().ShouldBe("next  2\n");
    }

    [Fact]
    public void BeginFormattedWrite_WhenAStatementScopeInsideEndedWithAStatementLeft_ShouldStillRefuseTheUnitOfTheOuterStatementScope()
    {
        // Arrange: one statement that is alive under the outer scope, and
        // one left unfinished under a scope inside it that has ended.
        using var output = new StringWriter();
        using var error = new StringWriter();
        using var io = new FortranIOContext(TestFortran.CreateIO()) { Output = output, Error = error, NewLine = "\n" };
        io.EnterCallScope();
        var outer = io.BeginFormattedWrite(Caller, 6, "('outer',I3)"u8);
        io.EnterCallScope();
        var left = io.BeginFormattedWrite(Caller, 0, "('left',I3)"u8);
        left.Write(1);
        io.LeaveCallScope();

        // Act
        var again = io.BeginFormattedWrite(Caller, 0, "('again',I3)"u8);
        again.Write(2);
        var taken = again.End();
        var refused = io.BeginFormattedWrite(Caller, 6, "('refused')"u8).End();
        outer.Write(3);
        outer.End().ShouldBe(0);
        io.LeaveCallScope();

        // Assert
        taken.ShouldBe(0);
        refused.ShouldBe(UnitHasActiveTransfer);
        error.ToString().ShouldBe("again  2\n");
        output.ToString().ShouldBe("outer  3\n");
    }

    [Fact]
    public void BeginFormattedWrite_WhenNoStatementScopeIsOpen_ShouldRefuseNothing()
    {
        // Arrange: nothing would tell when a statement was left unfinished,
        // so a unit keeps no note of one begun while no scope is open.
        using var output = new StringWriter();
        using var io = new FortranIOContext(TestFortran.CreateIO()) { Output = output, NewLine = "\n" };

        // Act
        var outer = io.BeginFormattedWrite(Caller, 6, "('outer',I3)"u8);
        var inner = io.BeginFormattedWrite(Caller, 6, "('inner',I3)"u8);
        inner.Write(1);
        var status = inner.End();
        outer.Write(2);
        outer.End().ShouldBe(0);

        // Assert
        status.ShouldBe(0);
        output.ToString().ShouldBe("inner  1\nouter  2\n");
    }

    [Fact]
    public void End_OfEveryKindOfStatement_ShouldLetGoOfItsUnit()
    {
        // Arrange: each kind begun and ended twice on its unit under one
        // call scope; a transfer not ended on the unit would refuse the second.
        var files = new MemoryFileProvider(FortranHeap.Native);
        using var io = new FortranIOContext(TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider) }, providers: [files]));
        io.Open(Caller, 11, file: "text"u8, status: "NEW"u8).ShouldBe(0);
        io.Open(Caller, 12, file: "bytes"u8, status: "NEW"u8, form: "UNFORMATTED"u8).ShouldBe(0);
        io.Open(Caller, 13, file: "records"u8, status: "NEW"u8, access: "DIRECT"u8, form: "FORMATTED"u8, recl: 8).ShouldBe(0);
        io.Open(Caller, 14, file: "numbers"u8, status: "NEW"u8, access: "DIRECT"u8, recl: 8).ShouldBe(0);
        io.EnterCallScope();
        int value;

        // Act & Assert
        for (var turn = 0; turn < 2; turn++)
        {
            value = turn;
            var formatted = io.BeginFormattedWrite(Caller, 11, "(I4)"u8);
            formatted.Write(turn);
            formatted.End().ShouldBe(0);
            var list = io.BeginListWrite(Caller, 11);
            list.Write(turn);
            list.End().ShouldBe(0);
            var unformatted = io.BeginUnformattedWrite(Caller, 12);
            unformatted.Write(&value, 4, 4);
            unformatted.End().ShouldBe(0);
            var record = io.BeginFormattedWrite(Caller, 13, "(I8)"u8, turn + 1);
            record.Write(turn);
            record.End().ShouldBe(0);
            var number = io.BeginUnformattedWrite(Caller, 14, turn + 1);
            number.Write(&value, 4, 4);
            number.End().ShouldBe(0);
        }

        io.Rewind(Caller, 11).ShouldBe(0);
        io.Rewind(Caller, 12).ShouldBe(0);
        for (var turn = 0; turn < 2; turn++)
        {
            var formatted = io.BeginFormattedRead(Caller, 11, "(I4)"u8);
            formatted.Read(&value);
            formatted.End().ShouldBe(0);
            value.ShouldBe(turn);
            var list = io.BeginListRead(Caller, 11);
            list.Read(&value);
            list.End().ShouldBe(0);
            value.ShouldBe(turn);
            var unformatted = io.BeginUnformattedRead(Caller, 12);
            unformatted.Read(&value, 4, 4);
            unformatted.End().ShouldBe(0);
            value.ShouldBe(turn);
            var record = io.BeginFormattedRead(Caller, 13, "(I8)"u8, turn + 1);
            record.Read(&value);
            record.End().ShouldBe(0);
            value.ShouldBe(turn);
            var number = io.BeginUnformattedRead(Caller, 14, turn + 1);
            number.Read(&value, 4, 4);
            number.End().ShouldBe(0);
            value.ShouldBe(turn);
        }

        io.LeaveCallScope();
    }

    [Fact]
    public void End_OfAStatementByRecordWhoseFormatCannotBeFollowed_ShouldLetGoOfItsUnit()
    {
        // Arrange: the format is found wrong after the unit was taken.
        var files = new MemoryFileProvider(FortranHeap.Native);
        using var io = new FortranIOContext(TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider) }, providers: [files]));
        io.Open(Caller, 13, file: "records"u8, status: "NEW"u8, access: "DIRECT"u8, form: "FORMATTED"u8, recl: 8).ShouldBe(0);
        io.EnterCallScope();

        // Act
        var wrong = io.BeginFormattedWrite(Caller, 13, "(I8"u8, 1).End();
        var right = io.BeginFormattedWrite(Caller, 13, "(I8)"u8, 1);
        right.Write(7);
        var status = right.End();
        io.LeaveCallScope();

        // Assert
        wrong.ShouldNotBe(0);
        wrong.ShouldNotBe(UnitHasActiveTransfer);
        status.ShouldBe(0);
    }

    [Fact]
    public void BeginUnformattedRead_WhenItBeginsAtTheEndOfTheFile_ShouldLetGoOfItsUnit()
    {
        // Arrange: a statement that fails as it begins, after the unit
        // was taken, has no unit to let go of as it ends.
        var files = new MemoryFileProvider(FortranHeap.Native);
        using var io = new FortranIOContext(TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(MemoryFileProvider) }, providers: [files]));
        io.Open(Caller, 12, file: "bytes"u8, status: "NEW"u8, form: "UNFORMATTED"u8).ShouldBe(0);
        io.Open(Caller, 11, file: "text"u8, status: "NEW"u8).ShouldBe(0);
        io.EnterCallScope();
        int value = 7;

        // Act: each kind of READ on a file that has nothing, and then a
        // WRITE to the same unit.
        var unformatted = io.BeginUnformattedRead(Caller, 12).End();
        var bytes = io.BeginUnformattedWrite(Caller, 12);
        bytes.Write(&value, 4, 4);
        var written = bytes.End();
        var formatted = io.BeginFormattedRead(Caller, 11, "(I4)"u8).End();
        var list = io.BeginListRead(Caller, 11).End();
        var wrong = io.BeginFormattedRead(Caller, 11, "(I4"u8).End();
        var text = io.BeginFormattedWrite(Caller, 11, "(I4)"u8);
        text.Write(value);
        var lined = text.End();
        io.LeaveCallScope();

        // Assert: the reads end at the end of the file or on the format,
        // and none of them keeps the unit from the statement after.
        unformatted.ShouldBeLessThan(0);
        formatted.ShouldBeLessThan(0);

        // A second read past the end of a file is an error of its own.
        list.ShouldNotBe(0);
        list.ShouldNotBe(UnitHasActiveTransfer);
        wrong.ShouldBeGreaterThan(0);
        wrong.ShouldNotBe(UnitHasActiveTransfer);
        written.ShouldBe(0);
        lined.ShouldBe(0);
    }

    [Fact]
    public void LeaveCallScope_WhenNoneIsOpen_ShouldRefuse()
    {
        // Arrange
        using var io = new FortranIOContext(TestFortran.CreateIO());
        io.IsInCallScope.ShouldBeFalse();
        io.EnterCallScope();
        io.IsInCallScope.ShouldBeTrue();
        io.LeaveCallScope();

        // Act & Assert
        io.IsInCallScope.ShouldBeFalse();
        Should.Throw<InvalidOperationException>(io.LeaveCallScope);
    }

    [Fact]
    public void EnterCallScope_WhenManyAreOpenOneInsideAnother_ShouldKeepEachApart()
    {
        // Arrange
        using var output = new StringWriter();
        using var io = new FortranIOContext(TestFortran.CreateIO()) { Output = output, NewLine = "\n" };
        const int Depth = 40;

        // Act: a statement alive under the first scope, asked for again
        // from far inside it.
        io.EnterCallScope();
        var outer = io.BeginFormattedWrite(Caller, 6, "('outer',I3)"u8);
        for (var depth = 1; depth < Depth; depth++)
        {
            io.EnterCallScope();
        }

        var refused = io.BeginFormattedWrite(Caller, 6, "('refused')"u8).End();
        for (var depth = 1; depth < Depth; depth++)
        {
            io.LeaveCallScope();
        }

        outer.Write(1);
        outer.End().ShouldBe(0);
        io.LeaveCallScope();

        // Assert
        refused.ShouldBe(UnitHasActiveTransfer);
        output.ToString().ShouldBe("outer  1\n");
    }
}
