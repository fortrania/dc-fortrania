using Shouldly;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// The guards of a call from outside translated code: which a procedure
/// is said to lack, that only those are put up and the same taken down,
/// and that none is left up where one cannot be put up.
/// </summary>
public class FortranContextGuardsTests
{
    private const CallGuards Both = CallGuards.Arena | CallGuards.StatementScope;

    [Fact]
    public void EnterGuards_WhenNoneIsUp_ShouldPutUpBothAndLeaveGuardsShouldTakeThemDown()
    {
        // Arrange
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.NeedsGuards(Both, region).ShouldBeTrue();

        // Act
        var opened = sut.EnterGuards(Both, region);
        var isUp = (region.CurrentSource, sut.IO.IsInStatementScope, sut.StaticLayoutArena.Depth, sut.NeedsGuards(Both, region));
        sut.LeaveGuards(opened);

        // Assert
        opened.ShouldBe(Both);
        isUp.ShouldBe((BufferSource.Arena, true, 1, false));
        region.CurrentSource.ShouldBe(BufferSource.None);
        sut.IO.IsInStatementScope.ShouldBeFalse();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
    }

    [Fact]
    public void EnterGuards_WhenOneIsUpAlready_ShouldPutUpTheOtherAloneAndLeaveTheFirstUp()
    {
        // Arrange: a statement scope a call further out opened.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.IO.BeginStatementScope();

        // Act
        var needs = sut.NeedsGuards(Both, region);
        var opened = sut.EnterGuards(Both, region);
        var again = sut.EnterGuards(Both, region);
        sut.LeaveGuards(again);
        sut.LeaveGuards(opened);

        // Assert: the call inside finds both up and puts up nothing.
        needs.ShouldBeTrue();
        opened.ShouldBe(CallGuards.Arena);
        again.ShouldBe(CallGuards.None);
        sut.IO.IsInStatementScope.ShouldBeTrue();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        sut.IO.EndStatementScope();
    }

    [Theory]
    [InlineData(BufferPlacement.Stack)]
    [InlineData(BufferPlacement.Balanced)]
    public void EnterGuards_WhenTheRegionKeepsTheStack_ShouldOpenNoCopyOfTheArena(BufferPlacement placement)
    {
        // Arrange
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], placement, hasLargeBuffers: false);

        // Act
        var needsArena = sut.NeedsGuards(CallGuards.Arena, region);
        var opened = sut.EnterGuards(Both, region);
        var depth = sut.StaticLayoutArena.Depth;
        sut.LeaveGuards(opened);

        // Assert
        needsArena.ShouldBeFalse();
        opened.ShouldBe(CallGuards.StatementScope);
        depth.ShouldBe(0);
        sut.IO.IsInStatementScope.ShouldBeFalse();
    }

    [Fact]
    public void EnterGuards_OfAProcedureThatNeedsNoCopyOfTheArena_ShouldPutUpTheStatementScopeAlone()
    {
        // Arrange: a region placed in the arena, of which the procedure
        // asks nothing.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);

        // Act
        var nothing = sut.EnterGuards(CallGuards.None, region);
        var needs = sut.NeedsGuards(CallGuards.StatementScope, region);
        var opened = sut.EnterGuards(CallGuards.StatementScope, region);
        var inside = (sut.NeedsGuards(CallGuards.StatementScope, region), sut.EnterGuards(CallGuards.StatementScope, region));
        sut.LeaveGuards(opened);

        // Assert
        nothing.ShouldBe(CallGuards.None);
        needs.ShouldBeTrue();
        opened.ShouldBe(CallGuards.StatementScope);
        inside.ShouldBe((false, CallGuards.None));
        sut.IO.IsInStatementScope.ShouldBeFalse();
        sut.StaticLayoutArena.Depth.ShouldBe(0);
    }

    [Fact]
    public void EnterGuards_WhenTheStatementScopeCannotBePutUp_ShouldLeaveNoCopyOfTheArenaOpen()
    {
        // Arrange: the input and output's context is gone, so the second
        // guard refuses after the first was put up.
        using var sut = CreateContext();
        var region = sut.StaticLayoutArena.Register("Library", 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        sut.IO.Dispose();

        // Act & Assert
        Should.Throw<ObjectDisposedException>(() => sut.EnterGuards(Both, region));
        sut.StaticLayoutArena.Depth.ShouldBe(0);
        region.CurrentSource.ShouldBe(BufferSource.None);
    }

    private static FortranContext CreateContext() =>
        new(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO());
}
