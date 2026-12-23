// Writes the runtime's micro-kernels, from the shapes the runtime lists,
// into its tree. Run by hand from the repository's root when the shapes or
// the way a micro-kernel is written change; the tests hold the files in
// the tree to what this writes.
using Dracocephalum.Numerics.Kernels;
using Fortrania.MicroKernelGenerator;

if (args.Length != 0 || !File.Exists(MicroKernelSource.GeneratedFile))
{
    await Console.Error.WriteLineAsync("Usage, from the repository's root: Fortrania.MicroKernelGenerator").ConfigureAwait(false);
    return 2;
}

await File.WriteAllTextAsync(MicroKernelSource.GeneratedFile, MicroKernelSource.Write(MicroKernelShape.Tiles)).ConfigureAwait(false);
await File.WriteAllTextAsync(OrderedMicroKernelSource.GeneratedFile, OrderedMicroKernelSource.Write(MicroKernelShape.OrderedTiles, MicroKernelShape.OrderedInPlaceTiles)).ConfigureAwait(false);
return 0;
