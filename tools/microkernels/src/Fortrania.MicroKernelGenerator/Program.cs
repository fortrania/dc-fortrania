// Writes the runtime's micro-kernels to the file given, from the shapes the
// runtime lists. Run by hand when the shapes or the way a micro-kernel is
// written change; the tests hold the file in the tree to what this writes.
using Fortrania.MicroKernelGenerator;
using Fortrania.Runtime;

if (args.Length != 1)
{
    await Console.Error.WriteLineAsync("Usage: Fortrania.MicroKernelGenerator <file to write>").ConfigureAwait(false);
    return 2;
}

await File.WriteAllTextAsync(args[0], MicroKernelSource.Write(MicroKernelShape.Tiles)).ConfigureAwait(false);
return 0;
