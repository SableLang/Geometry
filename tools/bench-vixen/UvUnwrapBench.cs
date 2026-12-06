// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Uv;
using Vixen.Geometry.Uv.Tests;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>UvUnwrap.Flatten</c> on the inputs of <c>benches/UvUnwrapBench.sb</c> (#24, #52): <c>ShapeCorpus</c>'s
///     sphere cut open and torus slit, each one chart, and the sphere in 1,000 strip charts, at
///     <see cref="UvSettings" />' defaults. <c>ShapeCorpus</c> is compiled here (<c>BenchVixen.csproj</c>).
/// </summary>
[Config(typeof(InProcessConfig))]
public class UvUnwrapBench {
    readonly Dictionary<string, (EditMesh Mesh, int[] Charts)> inputs = new();

    [GlobalSetup]
    public void Setup() {
        var sphere = ShapeCorpus.SphereCutOpen();
        var torus = ShapeCorpus.TorusSlit();

        inputs["sphere-cut-open"] = (sphere, ShapeCorpus.OneChart(sphere));
        inputs["torus-slit"] = (torus, ShapeCorpus.OneChart(torus));
        inputs["strips-1000"] = (sphere, ShapeCorpus.Strips(sphere, 1000));
    }

    [Benchmark]
    [Arguments("sphere-cut-open")]
    [Arguments("torus-slit")]
    [Arguments("strips-1000")]
    public int Flatten(string input) {
        var (mesh, charts) = inputs[input];

        return UvUnwrap.Flatten(mesh, charts, new()).Count;
    }
}
