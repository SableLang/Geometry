// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Uv;
using Vixen.Geometry.Uv.Tests;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>UvUnwrap.Charts</c> on the inputs of <c>benches/CharterBench.sb</c> (#25, #52): <c>ShapeCorpus</c>'s
///     dumbbell, sphere cut open and closed torus, at <see cref="UvSettings" />' defaults and with no scheduler, so
///     serially. <c>ShapeCorpus</c> is compiled here (<c>BenchVixen.csproj</c>).
/// </summary>
[Config(typeof(InProcessConfig))]
public class CharterBench {
    readonly Dictionary<string, EditMesh> inputs = new();

    [GlobalSetup]
    public void Setup() {
        inputs["dumbbell"] = ShapeCorpus.Dumbbell();
        inputs["sphere-cut-open"] = ShapeCorpus.SphereCutOpen();
        inputs["torus-closed"] = ShapeCorpus.TorusClosed();
    }

    [Benchmark]
    [Arguments("dumbbell")]
    [Arguments("sphere-cut-open")]
    [Arguments("torus-closed")]
    public int Charts(string input) => UvUnwrap.Charts(inputs[input], new()).Max() + 1;
}
