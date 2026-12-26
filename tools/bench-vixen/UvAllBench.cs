// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Uv;
using Vixen.Geometry.Uv.Tests;

namespace Geometry.BenchVixen;

/// <summary>
///     The whole unwrap (#27): <c>UvUnwrap.All</c> at the defaults into 1,024 texels, with no scheduler.
///     <c>benches/UvAllBench.sb</c> is its Sable side.
/// </summary>
[Config(typeof(InProcessConfig))]
public class UvAllBench {
    readonly Dictionary<string, EditMesh> inputs = new();

    [GlobalSetup]
    public void Setup() {
        inputs["dumbbell"] = ShapeCorpus.Dumbbell();
        inputs["sphere-cut-open"] = ShapeCorpus.SphereCutOpen();
        inputs["torus-closed"] = ShapeCorpus.TorusClosed();
        inputs["stairs"] = MeshShapes.Create(ShapeParameters.Default(ShapeKind.Stairs) with { Sides = 8, Steps = 8 });
    }

    [Benchmark]
    [Arguments("dumbbell")]
    [Arguments("sphere-cut-open")]
    [Arguments("torus-closed")]
    [Arguments("stairs")]
    public int All(string input) => UvUnwrap.All(inputs[input], new(), new() { Resolution = 1024 }, out _).ChartCount;
}
