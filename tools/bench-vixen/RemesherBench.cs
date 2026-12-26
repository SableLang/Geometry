// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="Remesher" /> on the inputs of <c>benches/RemesherBench.sb</c> (#42), <c>RemesherTests.Fixture</c>'s
///     sphere, difference and stairs, at the default budget. Serial and without its atlas in <c>Remesh</c>, and as by default in <c>Unfold</c>.
/// </summary>
[Config(typeof(InProcessConfig))]
public class RemesherBench {
    readonly Dictionary<string, EditMesh> sources = new() {
        ["sphere"] = MeshShapes.Create(ShapeParameters.Default(ShapeKind.Sphere) with { Sides = 24, Steps = 12 }),
        ["difference"] = Difference(),
        ["stairs"] = MeshShapes.Create(ShapeKind.Stairs)
    };

    internal static EditMesh Difference() => MeshBoolean.Apply(
        MeshShapes.Create(ShapeKind.Box),
        MeshShapes.Create(ShapeKind.Box),
        BooleanOperation.Difference,
        Matrix4x4.FromTranslation(new(0.6f, 0.4f, 0.3f))
    )!;

    [Benchmark]
    [Arguments("sphere")]
    [Arguments("difference")]
    [Arguments("stairs")]
    public int Remesh(string name) => Remesher.Remesh(sources[name], new() { GenerateUvs = false }, out _).FaceCount;

    /// <summary>With the output's own atlas, as by default; Vixen packs it on every core.</summary>
    [Benchmark]
    [Arguments("sphere")]
    [Arguments("stairs")]
    public int Unfold(string name) => Remesher.Remesh(sources[name], new(), out _).TexCoords.Length;
}
