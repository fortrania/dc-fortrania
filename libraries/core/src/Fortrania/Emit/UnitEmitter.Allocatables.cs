using Fortrania.Analysis;
using Fortrania.Syntax;

namespace Fortrania.Emit;

/// <content>
/// Writes allocatable arrays. One is three locals: the address of its
/// elements, which everything that reads an array reads; the record the
/// runtime knows it by, a descriptor with room for its dimensions; and
/// the address of that record. Its bounds are variables the unit was
/// given for them, set from the record after each <c>ALLOCATE</c>, so
/// that an element is found as that of any other array is.
/// </content>
internal sealed partial class UnitEmitter
{
    // What is added to an array's name for its record and for the address
    // of that.
    private const string StorageSuffix = "_storage";
    private const string DescriptorSuffix = "_array";

    // The most dimensions the runtime has a record with room for.
    private const int MostDimensions = 7;

    // The bytes of a record and of each dimension after it, as large as
    // they are in a process of 64 bits, where an address is the largest.
    private const int RecordBytes = 24;
    private const int DimensionBytes = 24;

    // The allocatable arrays of the method whose memory is given back as
    // it is left: all but those it keeps between calls.
    private IEnumerable<Symbol> Allocatables => _table.Symbols.Where(symbol => symbol.IsAllocatable && _named.Contains(symbol) && !IsKept(symbol));

    private static int AllocatableRecordBytes(int rank) => RecordBytes + (rank * DimensionBytes);

    // The locals of an allocatable array, which is not allocated as the
    // method begins, unless it is kept between calls: its record is then
    // among what the unit keeps, made a record at the first call, and its
    // address is read from there at every call.
    private void DeclareAllocatable(List<TreeStatement> file, Symbol symbol)
    {
        var rank = symbol.Dimensions.Count;
        if (rank > MostDimensions)
        {
            throw Unsupported($"an allocatable array of more than {MostDimensions} dimensions");
        }

        if (new[] { StorageSuffix, DescriptorSuffix }.Any(suffix => _table.Find(symbol.Name + suffix.ToUpperInvariant()) is not null))
        {
            throw Unsupported($"an allocatable array beside a name that is its own with {StorageSuffix} or {DescriptorSuffix} after it");
        }

        var type = symbol.Type!.Type.ToCSharpStorageType();
        var name = symbol.Name.ToCSharpLocal();

        // An element of text is as many bytes, its element units, as the
        // text is long; any other is one element unit, its number, which
        // the runtime takes when no count is given.
        TreeExpression[] elementUnitCount = symbol.Type.Type == DataType.Character ? [new TreeExpression.Integer(GetConstantLength(symbol))] : [];
        if (IsKept(symbol))
        {
            file.Add(new TreeStatement.Declare(
                "var",
                name + DescriptorSuffix,
                new TreeExpression.Call(
                    $"FortranArrayDescriptor.GetKeptAllocatable<{type}>",
                    [
                        Add(Plus(new TreeExpression.Local("__state")), Plus(new TreeExpression.Integer(_offsets[symbol.Name]))),
                        new TreeExpression.Integer(rank),
                        .. elementUnitCount,
                    ])));
            file.Add(new TreeStatement.Declare(type + "*", name, new TreeExpression.Local($"{name}{DescriptorSuffix}->Address")));
            return;
        }

        file.Add(new TreeStatement.Declare(type + "*", name, new TreeExpression.Null()));
        file.Add(new TreeStatement.Declare($"FortranArray{rank}D<{type}>", name + StorageSuffix, new TreeExpression.Local("default")));
        file.Add(new TreeStatement.Declare(
            "var",
            name + DescriptorSuffix,
            new TreeExpression.Call(
                $"FortranArrayDescriptor.InitializeAllocatable<{type}>",
                [new TreeExpression.AddressOf(new TreeExpression.Local(name + StorageSuffix)), new TreeExpression.Integer(rank), .. elementUnitCount])));
    }

    // ALLOCATE: each array in turn, and none after one that failed where
    // the statement has somewhere to say so; then the address and the
    // bounds of each read back from its record, which a failure left as
    // it was.
    private void WriteAllocate(Statement.Allocate allocate)
    {
        var arrays = allocate.Arrays.Select(array => Find(array.Name)).ToList();
        var calls = allocate.Arrays.Select((array, index) => new TreeExpression.Call(
            allocate.Status is null ? "_context.AllocateArray" : "_context.TryAllocateArray",
            [
                Descriptor(arrays[index]),
                .. array.Bounds.SelectMany(bound => new[] { GetBound(bound.Lower), GetBound(bound.Upper) }),
            ]));
        WriteWithStatus(calls, allocate.Status);
        WriteMessage(allocate.Message, allocate.Status);
        foreach (var array in arrays)
        {
            var descriptor = Descriptor(array);
            _body.Add(new TreeStatement.Assign(new TreeExpression.Local(Local(array)), new TreeExpression.Local($"{descriptor.Name}->Address")));
            foreach (var (index, bound) in array.Dimensions.Index())
            {
                ReadBack(bound.Lower, descriptor, "GetLowerBound", index);
                ReadBack(bound.Upper, descriptor, "GetUpperBound", index);
            }
        }
    }

    // DEALLOCATE: each array in turn, as ALLOCATE has them.
    private void WriteDeallocate(Statement.Deallocate deallocate)
    {
        var arrays = deallocate.Names.Select(Find).ToList();
        WriteWithStatus(
            arrays.Select(array => new TreeExpression.Call(deallocate.Status is null ? "_context.DeallocateArray" : "_context.TryDeallocateArray", [Descriptor(array)])),
            deallocate.Status);
        WriteMessage(deallocate.Message, deallocate.Status);
        foreach (var array in arrays)
        {
            _body.Add(new TreeStatement.Assign(new TreeExpression.Local(Local(array)), new TreeExpression.Null()));
        }
    }

    // What gives back the memory of every allocatable array of the method
    // that still has some, however the method is left.
    private List<TreeStatement> ReleaseAllocatables() =>
        [.. Allocatables.Select(TreeStatement (array) => new TreeStatement.Evaluate(new TreeExpression.Call("_context.ReleaseArray", [Descriptor(array)])))];

    // The calls of one statement: each by itself where a failure ends the
    // program, and otherwise the first stores its outcome and each after
    // it is made only while that is no failure.
    private void WriteWithStatus(IEnumerable<TreeExpression> calls, Expression? status)
    {
        var isFirst = true;
        foreach (var call in calls)
        {
            if (status is null)
            {
                _body.Add(new TreeStatement.Evaluate(call));
                continue;
            }

            var stores = Stored(status, call);
            _body.Add(isFirst
                ? stores
                : new TreeStatement.If([new TreeStatement.Branch(new TreeExpression.Binary(TreeExpression.Operation.Equal, Value(status).Node, new TreeExpression.Integer(0)), [stores])]));
            isFirst = false;
        }
    }

    // ERRMSG=: what went wrong, written where a status says something did.
    // Without STAT= a failure ends the program, and there is nothing to
    // write.
    private void WriteMessage(Expression? message, Expression? status)
    {
        if (message is null || status is null)
        {
            return;
        }

        var text = Value(message);
        var outcome = Value(status).Node;
        _body.Add(new TreeStatement.If(
        [
            new TreeStatement.Branch(
                new TreeExpression.Binary(TreeExpression.Operation.NotEqual, outcome, new TreeExpression.Integer(0)),
                [new TreeStatement.Evaluate(new TreeExpression.Call("FortranContext.WriteAllocationMessage", [outcome, text.Node, text.LengthNode!]))]),
        ]));
    }

    // A bound that is a variable made for it is set to what the record
    // says; one written as a number is that number always.
    private void ReadBack(Expression? bound, TreeExpression.Local descriptor, string method, int index)
    {
        if (bound is Expression.Name)
        {
            _body.Add(Stored(bound, new TreeExpression.Call($"{descriptor.Name}->{method}", [new TreeExpression.Integer(index + 1)])));
        }
    }

    // A whole number stored to a variable.
    private TreeStatement.Assign Stored(Expression variable, TreeExpression number)
    {
        var target = Target(variable);
        return new TreeStatement.Assign(target.Node, StoredNode(new Code(number, DataType.Integer), target.Type));
    }

    // A bound as it is written, and one where none is.
    private TreeExpression GetBound(Expression? bound) => bound is null ? new TreeExpression.Integer(1) : Value(bound).Node;

    private Symbol Find(string name) => _table.Find(name) is { IsAllocatable: true } symbol
        ? symbol
        : throw Unsupported($"{name} in ALLOCATE or DEALLOCATE, which is not an allocatable array");

    private TreeExpression.Local Descriptor(Symbol array) => new(Local(array) + DescriptorSuffix);
}
