// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>VoxelShrinkwrap.Run</c> on the input of <c>benches/VoxelShrinkwrapBench.sb</c> (#51, #261): a sphere of
///     128 by 64 at the finest grid, on the one thread it has. Internal to the remesher's project, so compiled here
///     (<c>BenchVixen.csproj</c>).
/// </summary>
[Config(typeof(SlowConfig))]
public class VoxelShrinkwrapBench {
    EditMesh sphere = null!;

    [GlobalSetup]
    public void Setup() => sphere = Inputs.Sphere(128, 64);

    [Benchmark]
    [Arguments(1)]
    public int ShrinkwrapAt96(int degree) {
        var soup = TriangleSoup.From(sphere);
        VoxelShrinkwrap.Run(soup, 0.001f);
        return soup.TriangleCount;
    }
}
