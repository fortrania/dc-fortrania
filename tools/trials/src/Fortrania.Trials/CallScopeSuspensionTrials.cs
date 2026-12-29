using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using Fortrania.Runtime;

namespace Fortrania.Trials;

/// <summary>
/// What a call through a procedure argument costs where it suspends the
/// call scope and resumes it and the procedure reached decides on a scope
/// of its own, against a copy of the arena opened for every such call by the
/// method whose address is passed: for a procedure with no buffers, for one
/// with a buffer in the arena, for a host's method that does not call back,
/// and for a procedure called by its name in its call scope, which has
/// one comparison more. <c>docs/design/runtime.md</c>, <em>A call from
/// outside runs in a call scope, which a context enters for a procedure
/// in one way</em>, has what was found.
/// </summary>
/// <remarks>
/// The methods are written as the translator writes them, and as it wrote
/// them before: the forwarders static, a procedure and what calls through
/// the pointer never compiled into their callers, and a pointer read from
/// a field, so that what is called is not in sight of the compiler. The
/// library's buffers are in the arena, sized as the reference sources'
/// largest project has them, and a call scope is entered while a
/// benchmark runs, as one is while a procedure calls what it was passed.
/// </remarks>
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
[SkipLocalsInit]
public unsafe class CallScopeSuspensionTrials : IDisposable
{
    // A benchmark is an instance method, which is what the library that
    // runs it looks for, whether or not it reads anything of its instance.
#pragma warning disable CA1822
    private const string NoBuffersCategory = "a procedure with no buffers";
    private const string BufferCategory = "a procedure with a buffer in the arena";
    private const string HostCategory = "a host's method that does not call back";
    private const string ByNameCategory = "a call by name, in its call scope";

    private FortranIO? _io;
    private FortranContext _context = null!;
    private Library _library = null!;
    private CallScope _outer;

    private delegate*<object, double*, double> _copyThenHalf;
    private delegate*<object, double*, double> _half;
    private delegate*<object, double*, double> _copyThenStore;
    private delegate*<object, double*, double> _store;
    private delegate*<object, double*, double> _host;

    [GlobalSetup]
    public void Make()
    {
        _io = new FortranIO(new FortranIOOptions(), FortranHeap.Native, []);
        _context = new FortranContext(new FortranContextOptions { LocalBufferPlacement = BufferPlacement.Arena }, FortranClock.System, FortranHeap.Native, _io);
        _library = _context.GetOrCreate<Library>();
        _outer = _context.EnterCallScope(CallScopeFeatures.Arena, _library.Region);
        _copyThenHalf = &ForwardHalfInACopy;
        _half = &ForwardHalf;
        _copyThenStore = &ForwardStoreInACopy;
        _store = &ForwardStore;
        _host = &HalveAsAHost;
    }

    [GlobalCleanup]
    public void Dispose()
    {
        if (_io is not null)
        {
            _context.LeaveCallScope(_outer);
            _context.Dispose();
            _io.Dispose();
            _io = null;
        }

        GC.SuppressFinalize(this);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    [BenchmarkCategory(NoBuffersCategory)]
    public double CopyOpenedForNoBuffers() => _library.Call(_copyThenHalf);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    [BenchmarkCategory(NoBuffersCategory)]
    public double SuspendedForNoBuffers() => _library.CallSuspended(_half);

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    [BenchmarkCategory(BufferCategory)]
    public double CopyOpenedForABuffer() => _library.Call(_copyThenStore);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    [BenchmarkCategory(BufferCategory)]
    public double SuspendedForABuffer() => _library.CallSuspended(_store);

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    [BenchmarkCategory(HostCategory)]
    public double HostCalled() => _library.Call(_host);

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    [BenchmarkCategory(HostCategory)]
    public double HostCalledSuspended() => _library.CallSuspended(_host);

    [Benchmark(Baseline = true, OperationsPerInvoke = TrialConfig.Repeats)]
    [BenchmarkCategory(ByNameCategory)]
    public double ByNameAskingTheRegion() => _library.CallByNameAskingTheRegion();

    [Benchmark(OperationsPerInvoke = TrialConfig.Repeats)]
    [BenchmarkCategory(ByNameCategory)]
    public double ByNameAskingTheContext() => _library.CallByName();

    // As it was written: a copy of the arena for the call, whatever the
    // procedure needs.
    private static double ForwardHalfInACopy(object target, double* a1)
    {
        Library owner = Unsafe.As<Library>(target);
        owner.Context.StaticLayoutArena.Push();
        try
        {
            return owner.Half(a1);
        }
        finally
        {
            owner.Context.StaticLayoutArena.Pop();
        }
    }

    private static double ForwardStoreInACopy(object target, double* a1)
    {
        Library owner = Unsafe.As<Library>(target);
        owner.Context.StaticLayoutArena.Push();
        try
        {
            return owner.StoreAskingTheRegion(a1);
        }
        finally
        {
            owner.Context.StaticLayoutArena.Pop();
        }
    }

    // As it is written: the procedure by its name, which decides.
    private static double ForwardHalf(object target, double* a1) => Unsafe.As<Library>(target).Half(a1);

    private static double ForwardStore(object target, double* a1) => Unsafe.As<Library>(target).Store(a1);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double HalveAsAHost(object target, double* x) => *x / 2;

    // A library as the translator writes its class.
    private sealed class Library : IFortranLibrary<Library>
    {
        private const CallScopeFeatures Needed = CallScopeFeatures.Arena;

        private Library(FortranContext context)
        {
            Context = context;
            Region = context.StaticLayoutArena.Register(TrialProject.Get("Library"), typeof(TrialProject), 380184, 380184, [], BufferPlacement.Arena, hasLargeBuffers: false);
        }

        public FortranContext Context { get; }

        public IFortranProject Project => TrialProject.Get("Library");

        public StaticLayoutRegion Region { get; }

        public static Library Create(FortranContext context) => new(context);

        // What a procedure that takes another does with it, as it was
        // written and as it is.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public double Call(delegate*<object, double*, double> f)
        {
            var sum = 0.0;
            var x = 1.5;
            for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
            {
                sum += f(this, &x);
            }

            return sum;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public double CallSuspended(delegate*<object, double*, double> f)
        {
            var sum = 0.0;
            var x = 1.5;
            for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
            {
                sum += Context.ResumeCallScope(f(Context.SuspendCallScope(this), &x));
            }

            return sum;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public double CallByNameAskingTheRegion()
        {
            var sum = 0.0;
            var x = 1.5;
            for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
            {
                sum += StoreAskingTheRegion(&x);
            }

            return sum;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public double CallByName()
        {
            var sum = 0.0;
            var x = 1.5;
            for (var repeat = 0; repeat < TrialConfig.Repeats; repeat++)
            {
                sum += Store(&x);
            }

            return sum;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        public double Half(double* x) => *x / 2;

        // A procedure with a buffer, as it was written: a copy where the
        // region says none is open.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double StoreAskingTheRegion(double* x)
        {
            if (Region.CurrentSource == BufferSource.None)
            {
                return StoreInACopy(x);
            }

            return StoreCore(x);
        }

        // And as it is: a call scope where the context says it needs one.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double Store(double* x)
        {
            if (Context.NeedsCallScope(Needed, Region))
            {
                return StoreScoped(x);
            }

            return StoreCore(x);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private double StoreInACopy(double* x)
        {
            Context.StaticLayoutArena.Push();
            try
            {
                return StoreCore(x);
            }
            finally
            {
                Context.StaticLayoutArena.Pop();
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private double StoreScoped(double* x)
        {
            var scope = Context.EnterCallScope(Needed, Region);
            try
            {
                return StoreCore(x);
            }
            finally
            {
                Context.LeaveCallScope(scope);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private double StoreCore(double* x)
        {
            double* work = (double*)Region.Start;
            work[0] = *x;
            work[7] = work[0] / 2;
            return work[7];
        }
    }
}
