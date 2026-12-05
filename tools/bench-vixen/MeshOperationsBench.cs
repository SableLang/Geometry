// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="MeshOperations" /> on the inputs of <c>benches/MeshOperationsBench.sb</c> (#51):
///     extrude and subdivide, each on a fresh copy made outside the time.
/// </summary>
[Config(typeof(PerInvocationConfig))]
public class MeshOperationsBench {
    EditMesh sphere = null!;
    EditMesh torus = null!;
    int[] half = [];
    int[] all = [];
    EditMesh copy = null!;

    [GlobalSetup]
    public void Setup() {
        sphere = Inputs.Sphere(256, 256);
        torus = Inputs.Torus(256, 128);
        half = Inputs.FirstFaces(sphere.FaceCount / 2);
        all = Inputs.FirstFaces(torus.FaceCount);
    }

    [IterationSetup(Target = nameof(Extrude))]
    public void CopySphere() => copy = new(sphere);

    [IterationSetup(Target = nameof(Subdivide))]
    public void CopyTorus() => copy = new(torus);

    [Benchmark]
    [Arguments("sphere-256-half")]
    public int Extrude(string input) => MeshOperations.Extrude(copy, half, 0.05f).Count;

    [Benchmark]
    [Arguments("torus-256")]
    public int Subdivide(string input) => MeshOperations.Subdivide(copy, all).Count;
}

/// <summary>
///     The two quadratic scans: stitch on the closed torus (nothing inserted, so the mesh is left as it was)
///     and merge by distance on the sphere (nothing within 1e-5, so nothing merged). Each takes seconds, so
///     few samples.
/// </summary>
[Config(typeof(SlowConfig))]
public class MeshOperationsScanBench {
    EditMesh sphere = null!;
    EditMesh torus = null!;

    [GlobalSetup]
    public void Setup() {
        sphere = Inputs.Sphere(256, 256);
        torus = Inputs.Torus(256, 128);
    }

    [Benchmark]
    [Arguments("torus-256")]
    public int Stitch(string input) => MeshOperations.Stitch(torus);

    [Benchmark]
    [Arguments("sphere-256")]
    public int MergeByDistance(string input) => MeshOperations.MergeByDistance(sphere, 1e-5f);
}
