// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;

namespace Geometry.BenchVixen;

/// <summary>Vixen's <see cref="MeshSurfaces" />' normals on the input of <c>benches/MeshSurfacesBench.sb</c> (#51).</summary>
[Config(typeof(InProcessConfig))]
public class MeshSurfacesBench {
    EditMesh sphere = null!;

    [GlobalSetup]
    public void Setup() => sphere = Inputs.Sphere(256, 256);

    [Benchmark]
    [Arguments("sphere-256")]
    public int Normals(string input) => MeshSurfaces.Normals(sphere).Length;
}

/// <summary>Auto-smooth, which sets the faces' smoothing: a fresh copy before each invocation, outside the time.</summary>
[Config(typeof(PerInvocationConfig))]
public class MeshSurfacesSmoothBench {
    EditMesh sphere = null!;
    EditMesh copy = null!;

    [GlobalSetup]
    public void Setup() => sphere = Inputs.Sphere(256, 256);

    [IterationSetup]
    public void Copy() => copy = new(sphere);

    [Benchmark]
    [Arguments("sphere-256")]
    public int AutoSmooth(string input) => MeshSurfaces.AutoSmooth(copy);
}
