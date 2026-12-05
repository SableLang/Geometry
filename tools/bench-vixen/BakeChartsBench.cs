// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's internal <c>BakeCharts.Build</c> (#29), reached by reflection, on the inputs of
///     <c>benches/BakeChartsBench.sb</c>: the targets of #53 — the unwrapped icosphere of 3 subdivisions and
///     the hard box at 1024², the band of 256 × 128 at 2048² — on one thread and on every worker. The
///     meshes are the oracle exporter's (<c>tools/oracle/Baking.cs</c>), compiled in.
/// </summary>
[Config(typeof(InProcessConfig))]
public class BakeChartsBench {
    Func<EditMesh, BakeSettings, ParallelOptions, CancellationToken, object> build = null!;
    EditMesh sphere = null!;
    EditMesh box = null!;
    EditMesh band = null!;

    [Params(1, 0)]
    public int Threads { get; set; }

    [GlobalSetup]
    public void Setup() {
        var charts = typeof(MapBaker).Assembly.GetType("Vixen.Geometry.Remeshing.BakeCharts", throwOnError: true)!;

        build = charts.GetMethod("Build", BindingFlags.Public | BindingFlags.Static)!
            .CreateDelegate<Func<EditMesh, BakeSettings, ParallelOptions, CancellationToken, object>>();
        sphere = Oracle.Baking.Unwrapped(Oracle.Baking.Icosphere(3, 1f));
        box = Oracle.Baking.HardBox();
        band = Oracle.Baking.Band(256, 128);
    }

    [Benchmark]
    public object SphereAt1024() => Build(sphere, 1024);

    [Benchmark]
    public object HardBoxAt1024() => Build(box, 1024);

    [Benchmark]
    public object BandAt2048() => Build(band, 2048);

    object Build(EditMesh target, int resolution) =>
        build(
            target,
            new() { Resolution = resolution, Threads = Threads },
            new() { MaxDegreeOfParallelism = Threads == 0 ? -1 : Threads },
            CancellationToken.None
        );
}
