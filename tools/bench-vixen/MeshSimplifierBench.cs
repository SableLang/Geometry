// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Rendering.VirtualGeometry;
using Simplifier = Vixen.Geometry.MeshSimplifier;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="Simplifier" /> on the inputs of <c>benches/MeshSimplifierBench.sb</c> (#51), run as
///     <c>MeshSimplifierTests</c>' helper runs it: the <c>MeshShapes</c> sphere at 224 × 224, closed, and
///     <c>Shapes.Grid(224)</c> with its outline locked, each simplified to 10,000 triangles.
/// </summary>
[Config(typeof(InProcessConfig))]
public class MeshSimplifierBench {
    readonly Dictionary<string, (Vector3[] Positions, int[] Indices, int[] Welded, bool[] Seam, float[] Error, HashSet<long> Locked)> inputs = [];

    [GlobalSetup]
    public void Setup() {
        var sphere = Inputs.Sphere(224, 224);

        inputs["sphere-100k-to-10k"] = Input(new() { Positions = sphere.Positions.ToArray(), Indices = sphere.Triangulate() }, false);
        inputs["grid-100k-to-10k"] = Input(Shapes.Grid(224), true);
    }

    static (Vector3[], int[], int[], bool[], float[], HashSet<long>) Input(MeshletBuildInput mesh, bool lockOutline) {
        var welded = Topology.Weld(mesh.Positions);
        var locked = lockOutline
            ? Topology.BoundaryEdges(mesh.Indices, welded, Enumerable.Range(0, mesh.Indices.Length / 3).ToArray())
            : [];

        return (mesh.Positions, mesh.Indices, welded, Topology.FindSeams(mesh, welded), new float[mesh.Positions.Length], locked);
    }

    [Benchmark]
    [Arguments("sphere-100k-to-10k")]
    [Arguments("grid-100k-to-10k")]
    public int Simplify(string input) {
        var made = inputs[input];

        return Simplifier.Simplify(made.Positions, made.Welded, made.Seam, made.Error, made.Indices, made.Locked, 10_000).Corners.Length;
    }
}
