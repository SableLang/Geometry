// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>MapBaker.Bake</c> (#31) on the inputs of <c>benches/MapBakerBench.sb</c>: the normals and the
///     height alone at 1024², from an icosphere of 5 subdivisions onto the unwrapped icosphere of 3 (in tangent
///     space) and from one of 4 at radius 1.2 onto the hard box (in object space, rays reaching half the
///     diagonal), on one thread and on every worker. The meshes are the oracle exporter's generators
///     (<c>tools/oracle/Baking.cs</c>), compiled in.
/// </summary>
[Config(typeof(SlowConfig))]
public class MapBakerBench {
    EditMesh sphereSource = null!;
    EditMesh sphere = null!;
    EditMesh boxSource = null!;
    EditMesh box = null!;

    [Params(1, 0)]
    public int Threads { get; set; }

    [GlobalSetup]
    public void Setup() {
        sphereSource = Oracle.Baking.Icosphere(5, 1f);
        sphere = Oracle.Baking.Unwrapped(Oracle.Baking.Icosphere(3, 1f));
        boxSource = Oracle.Baking.Icosphere(4, 1.2f);
        box = Oracle.Baking.HardBox();
    }

    [Benchmark]
    public int BakeSphereAt1024() =>
        MapBaker.Bake(sphereSource, sphere, new() { Resolution = 1024, Threads = Threads }).Covered;

    [Benchmark]
    public int BakeHardBoxAt1024() =>
        MapBaker.Bake(
                boxSource,
                box,
                new() { Resolution = 1024, Threads = Threads, Space = BakeSpace.Object, SearchRadius = 0.5f }
            )
            .Covered;
}
