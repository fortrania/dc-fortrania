using System.Text;
using Shouldly;
using static Fortrania.Runtime.Tests.ProgramUnits;

namespace Fortrania.Runtime.Tests;

/// <summary>
/// What the runtime itself calls of a host's while a call runs: a file
/// and its provider, a writer that stands for the screen, whoever
/// listens as a file closes or a program pauses. Any of them may call
/// back into a library, so each finds the call scope suspended, and a
/// procedure it calls would be given a call scope of its own.
/// </summary>
public unsafe class FortranContextHostCallTests
{
    private readonly List<(string What, bool IsSuspended)> _seen = [];
    private FortranContext? _context;
    private StaticLayoutRegion? _region;

    [Fact]
    public void Statements_WhenTheyCallAHostsProviderAndItsFile_ShouldSuspendTheCallScopeForEachCallAndResumeIt()
    {
        // Arrange: a call scope entered, as for a call from outside.
        var provider = new HostProvider(Note);
        using var sut = CreateContext(TestFortran.CreateIO(new FortranIOOptions { DefaultProvider = nameof(HostProvider) }, providers: [provider]));
        var region = Enter(sut, out var scope);
        sut.IO.FileClosing += (in FortranFileClosing _) => Note("FileClosing");

        // Act
        sut.IO.Open(Caller, 11, file: "host.txt"u8, status: "OLD"u8).ShouldBe(0);
        Write(sut, 11);
        sut.IO.Close(Caller, 11, status: "DELETE"u8).ShouldBe(0);
        var isSuspendedAfter = sut.NeedsCallScope(CallScopeFeatures.Arena, region);
        sut.LeaveCallScope(scope);

        // Assert
        _seen.Select(seen => seen.What).Distinct().ShouldBe(["Exists", "Open", "Write", "FileClosing", "Dispose", "Delete"], ignoreOrder: true);
        _seen.ShouldAllBe(seen => seen.IsSuspended);
        isSuspendedAfter.ShouldBeFalse();
    }

    [Fact]
    public void Write_WhenAHostsWriterStandsForTheScreen_ShouldSuspendTheCallScopeWhileItIsWrittenTo()
    {
        // Arrange
        using var sut = CreateContext(TestFortran.CreateIO());
        var region = Enter(sut, out var scope);
        using var writer = new NotingWriter(Note);
        sut.IO.Output = writer;

        // Act
        Write(sut, 6);
        var isSuspendedAfter = sut.NeedsCallScope(CallScopeFeatures.Arena, region);
        sut.LeaveCallScope(scope);

        // Assert
        _seen.ShouldNotBeEmpty();
        _seen.ShouldAllBe(seen => seen.IsSuspended);
        isSuspendedAfter.ShouldBeFalse();
    }

    [Fact]
    public void Pause_WhenSomeoneIsTold_ShouldSuspendTheCallScopeWhileTheyAnswer()
    {
        // Arrange
        using var sut = CreateContext(TestFortran.CreateIO());
        var region = Enter(sut, out var scope);
        sut.Pausing += (_, pausing) =>
        {
            Note("Pausing");
            pausing.Response = FortranPauseResponse.Resume;
        };

        // Act
        sut.Pause(new PausingLibrary(sut), Caller, "HERE"u8);
        var isSuspendedAfter = sut.NeedsCallScope(CallScopeFeatures.Arena, region);
        sut.LeaveCallScope(scope);

        // Assert
        _seen.ShouldBe([("Pausing", true)]);
        isSuspendedAfter.ShouldBeFalse();
    }

    private static FortranContext CreateContext(FortranIO io) =>
        new(new FortranContextOptions { LocalBufferPlacement = BufferPlacement.Arena }, FortranClock.System, FortranHeap.Native, io);

    private static void Write(FortranContext context, int unit)
    {
        var bytes = "A LINE"u8;
        var writer = context.IO.BeginFormattedWrite(Caller, unit, "(A)"u8);
        fixed (byte* text = bytes)
        {
            writer.Write(text, bytes.Length);
        }

        writer.End().ShouldBe(0);
    }

    // A region in the arena and a call scope entered for it: a procedure
    // then needs a call scope of its own only while this one is suspended.
    private StaticLayoutRegion Enter(FortranContext context, out CallScope scope)
    {
        var region = context.StaticLayoutArena.Register(TestProject.Get("Library"), typeof(TestProject), 100, 100, [], BufferPlacement.Arena, hasLargeBuffers: false);
        scope = context.EnterCallScope(CallScopeFeatures.Arena, region);
        context.NeedsCallScope(CallScopeFeatures.Arena, region).ShouldBeFalse();
        _region = region;
        _context = context;
        return region;
    }

    private void Note(string what) => _seen.Add((what, _context!.NeedsCallScope(CallScopeFeatures.Arena, _region!)));

    private sealed class PausingLibrary(FortranContext context) : FortranLibrary(context)
    {
        public override IFortranProject Project => TestProject.Value;
    }

    private sealed class NotingWriter(Action<string> note) : StringWriter
    {
        public override void Write(char value)
        {
            note("Write");
            base.Write(value);
        }

        public override void Write(char[] buffer, int index, int count)
        {
            note("Write");
            base.Write(buffer, index, count);
        }

        public override void Write(ReadOnlySpan<char> buffer)
        {
            note("Write");
            base.Write(buffer);
        }

        public override void Write(string? value)
        {
            note("Write");
            base.Write(value);
        }
    }

    private sealed class HostProvider(Action<string> note) : IFortranFileProvider
    {
        public bool Exists(in FortranFileRequest request)
        {
            note("Exists");
            return true;
        }

        public FortranFileIdentity Identify(in FortranFileRequest request) => new(request.Name);

        public FortranFile Open(in FortranFileRequest request)
        {
            note("Open");
            return new HostFile(note);
        }

        public void Delete(in FortranFileRequest request) => note("Delete");
    }

    private sealed class HostFile(Action<string> note) : FortranFile
    {
        private readonly MemoryStream _bytes = new();

        public override long Length => _bytes.Length;

        public override bool CanWrite => true;

        public override int Read(long offset, Span<byte> buffer)
        {
            note("Read");
            _bytes.Position = offset;
            return _bytes.Read(buffer);
        }

        public override void Write(long offset, ReadOnlySpan<byte> buffer)
        {
            note("Write");
            _bytes.Position = offset;
            _bytes.Write(buffer);
        }

        public override void Truncate(long length) => _bytes.SetLength(length);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                note("Dispose");
                _bytes.Dispose();
            }
        }
    }
}
