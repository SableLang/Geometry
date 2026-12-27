// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Rendering.VirtualGeometry;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="MeshletCut" /> on the input of <c>benches/MeshletCutBench.sb</c> (#51, #57): the DAG of a
///     sphere of 81,920 triangles, each side's own, cut at a threshold and to a budget of the whole mesh.
/// </summary>
[Config(typeof(InProcessConfig))]
public class MeshletCutBench {
    MeshletMesh mesh = null!;

    [GlobalSetup]
    public void Setup() => mesh = MeshletBuilder.Build(Shapes.Sphere(6));

    [Benchmark]
    public int CutByError() => MeshletCut.SelectByError(mesh, 0f).Length;

    [Benchmark]
    public int CutByBudget() => MeshletCut.SelectByBudget(mesh, 81920).Length;
}
