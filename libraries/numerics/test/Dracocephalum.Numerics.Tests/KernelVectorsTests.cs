using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using Dracocephalum.Numerics.Kernels;
using Shouldly;

namespace Dracocephalum.Numerics.Tests;

/// <summary>
/// Which vectors the kernel takes: with every width allowed, those of 512
/// bits where the processor has them, whatever the platform prefers.
/// </summary>
public class KernelVectorsTests
{
    [Fact]
    public void HasWide_InTheseTests_ShouldFollowTheProcessorAndNotThePreference()
    {
        // Act & Assert: with every width allowed the kernel takes vectors
        // of 512 bits wherever the processor has them or the platform uses
        // them, and vectors at all wherever the platform has them.
        KernelVectors.HasWide<double>(int.MaxValue).ShouldBe(Vector512.IsHardwareAccelerated || Avx512F.IsSupported);
        KernelVectors.HasAny<double>(int.MaxValue).ShouldBe(Vector128.IsHardwareAccelerated);
        var narrower = Vector256.IsHardwareAccelerated ? MicroKernelShape.VectorKind.Bits256 : MicroKernelShape.VectorKind.Bits128;
        KernelVectors.ChooseKind<double>(int.MaxValue).ShouldBe(KernelVectors.HasWide<double>(int.MaxValue) ? MicroKernelShape.VectorKind.Bits512 : narrower);
    }
}
