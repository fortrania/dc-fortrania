using System.Text;
using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// A program that ends itself leaves its files as it wrote them: what its
/// units hold of them is written before the exception that ends it is
/// thrown, by <c>STOP</c> and by <c>EXIT</c>, whatever its host does with
/// the context afterwards.
/// </summary>
public sealed unsafe class FortranStopTests : IDisposable
{
    private readonly string _path = Path.Combine(AppContext.BaseDirectory, Guid.NewGuid().ToString("N") + ".bin");

    public void Dispose() => File.Delete(_path);

    [Fact]
    public void Stop_WhenAUnitHoldsWhatItsFileHasNot_ShouldWriteItAndGiveTheExceptionToThrow()
    {
        // Arrange
        using var context = CreateContext();
        var library = new StoppingLibrary(context);
        WriteARecord(context);
        var held = new FileInfo(_path).Length;

        // Act
        var sut = Fortran.Stop(context, library, Caller, 7);
        var said = Fortran.Stop(context, library, Caller, 0, "DONE"u8);

        // Assert
        held.ShouldBe(0);
        new FileInfo(_path).Length.ShouldBe(8);
        sut.ExitCode.ShouldBe(7);
        sut.Reason.ShouldBe(FortranStopReason.Stop);
        sut.Library.ShouldBeSameAs(library);
        sut.ProgramUnit.ShouldBeSameAs(Caller);
        said.Text.ShouldBe("DONE");
    }

    [Fact]
    public void Exit_WhenAUnitHoldsWhatItsFileHasNot_ShouldWriteItAndGiveTheExceptionToThrow()
    {
        // Arrange
        using var sut = CreateContext();
        var library = new StoppingLibrary(sut);
        WriteARecord(sut);

        // Act
        var stop = Fortran.Exit(sut, library, Caller);

        // Assert
        new FileInfo(_path).Length.ShouldBe(8);
        stop.Reason.ShouldBe(FortranStopReason.Exit);
    }

    private static FortranContext CreateContext() =>
        new(new FortranContextOptions(), FortranClock.System, FortranHeap.Native, TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(DiskFileProvider), BufferSize = 4096 }));

    private void WriteARecord(FortranContext context)
    {
        context.IO.Open(Caller, 11, file: Encoding.UTF8.GetBytes(_path), access: "DIRECT"u8, recl: 8).ShouldBe(0);
        long value = 5;
        var writer = context.IO.BeginUnformattedWrite(Caller, 11, 1);
        writer.Write(&value, 8, 8);
        writer.End().ShouldBe(0);
    }

    private sealed class StoppingLibrary(FortranContext context) : FortranLibrary(context)
    {
        public override IFortranProject Project => TestProject.Value;
    }
}
