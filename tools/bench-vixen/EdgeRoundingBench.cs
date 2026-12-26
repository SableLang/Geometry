// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's internal <c>EdgeRounding.Build</c> (#33), reached by reflection, on the input of
///     <c>benches/EdgeRoundingBench.sb</c>: every edge of an icosphere of 5 subdivisions, a hundredth of its
///     diagonal wide. The mesh is the oracle exporter's generator (<c>tools/oracle/Baking.cs</c>), compiled in.
/// </summary>
[Config(typeof(InProcessConfig))]
public class EdgeRoundingBench {
    Func<EditMesh, BakeRounding, float, object?> build = null!;
    EditMesh mesh = null!;
    float width;

    PropertyInfo count = null!;

    [Params("sphere-5")]
    public string Mesh { get; set; } = "";

    [GlobalSetup]
    public void Setup() {
        var rounding = typeof(MapBaker).Assembly.GetType("Vixen.Geometry.Remeshing.EdgeRounding", throwOnError: true)!;

        build = rounding.GetMethod("Build", BindingFlags.Public | BindingFlags.Static)!
            .CreateDelegate<Func<EditMesh, BakeRounding, float, object?>>();
        count = rounding.GetProperty("Count")!;
        mesh = Oracle.Baking.Icosphere(5, 1f);

        var bounds = mesh.Bounds;

        width = (bounds.Maximum - bounds.Minimum).Length() * 0.01f;
    }

    [Benchmark]
    public int BuildEdgeRounding() => (int)count.GetValue(build(mesh, new BakeRounding(0.01f, RoundedEdges.Angle, 0f), width))!;
}

/// <summary>
///     Vixen's <c>MapBaker.Bake</c> with an edge rounding and an edge map (#33), on the inputs of
///     <c>benches/EdgeRoundingBench.sb</c>: the hard box onto itself at 1024², in object space, its edges rounded
///     a twentieth of its diagonal and its hard edges marked, on one thread and on every worker.
/// </summary>
[Config(typeof(SlowConfig))]
public class EdgeRoundingBakeBench {
    EditMesh box = null!;

    [Params(1, 0)]
    public int Threads { get; set; }

    [GlobalSetup]
    public void Setup() => box = Oracle.Baking.HardBox();

    [Benchmark]
    public int BakeRoundedHardBoxAt1024() =>
        MapBaker.Bake(
                box,
                box,
                new() {
                    Resolution = 1024,
                    Threads = Threads,
                    Space = BakeSpace.Object,
                    SearchRadius = 0.01f,
                    Maps = MeshMaps.Edges,
                    Rounding = new BakeRounding(0.05f)
                }
            )
            .Covered;
}
