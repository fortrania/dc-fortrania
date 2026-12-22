using Dracocephalum.Benchmarking;

using var stopping = new CancellationTokenSource();
Console.CancelKeyPress += (_, pressed) =>
{
    pressed.Cancel = true;
    stopping.Cancel();
};

return await BenchmarkCommand.RunAsync(args, Console.Out, Console.Error, Directory.GetCurrentDirectory(), TimeProvider.System, stopping.Token);
