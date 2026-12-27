// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Rendering.DistanceFields;
using Shapes = Vixen.Rendering.DistanceFields.Tests.Shapes;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="MeshDistanceFieldBaker" /> on the inputs of
///     <c>benches/MeshDistanceFieldBakerBench.sb</c> (#44): the sphere of 32 rings and 64 segments at 32 and
///     64, and the 2 × 0.25 × 0.25 box at 32, 32 sign rays, serial and parallel. Vixen has no
///     distance-field benchmark of its own.
/// </summary>
[Config(typeof(InProcessConfig))]
public class DistanceFieldBench {
    (Vector3[] Vertices, int[] Indices) sphere;
    (Vector3[] Vertices, int[] Indices) box;
    (Vector3[] Vertices, int[] Indices) panel;

    [Params(false, true)]
    public bool Parallel { get; set; }

    [GlobalSetup]
    public void Setup() {
        sphere = Shapes.Sphere(1f, 32, 64);
        panel = ([..sphere.Vertices.Select(static at => new Vector3(at.X, at.Y, at.Z * 0.02f))], sphere.Indices);
        box = Shapes.Box(new(2f, 0.25f, 0.25f));
    }

    [Benchmark]
    public float SphereAt32() => Bake(sphere, 32);

    [Benchmark]
    public float SphereAt64() => Bake(sphere, 64);

    [Benchmark]
    public float LongBoxAt32() => Bake(box, 32);

    /// <summary>Two or three slices along Z (#204).</summary>
    [Benchmark]
    public float PanelAt128() => Bake(panel, 128);

    float Bake((Vector3[] Vertices, int[] Indices) mesh, int resolution) =>
        MeshDistanceFieldBaker.Bake(mesh.Vertices, mesh.Indices, new() { Resolution = resolution, Parallel = Parallel }).Distances[0];
}
