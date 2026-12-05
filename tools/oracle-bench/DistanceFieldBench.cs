// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;
using Vixen.Core.Mathematics;
using Vixen.Rendering.DistanceFields;
using Shapes = Vixen.Rendering.DistanceFields.Tests.Shapes;

namespace Geometry.OracleBench;

/// <summary>
///     Vixen's <see cref="MeshDistanceFieldBaker" /> on the inputs of
///     <c>benches/MeshDistanceFieldBakerBench.sb</c> (#44): the sphere of 32 rings and 64 segments at 32 and
///     64, and the 2 × 0.25 × 0.25 box at 32, 32 sign rays, serial and parallel. Vixen has no
///     distance-field benchmark of its own.
/// </summary>
[MemoryDiagnoser]
public class DistanceFieldBench {
    (Vector3[] Vertices, int[] Indices) sphere;
    (Vector3[] Vertices, int[] Indices) box;

    [Params(false, true)]
    public bool Parallel { get; set; }

    [GlobalSetup]
    public void Setup() {
        sphere = Shapes.Sphere(1f, 32, 64);
        box = Shapes.Box(new(2f, 0.25f, 0.25f));
    }

    [Benchmark]
    public float SphereAt32() => Bake(sphere, 32);

    [Benchmark]
    public float SphereAt64() => Bake(sphere, 64);

    [Benchmark]
    public float LongBoxAt32() => Bake(box, 32);

    float Bake((Vector3[] Vertices, int[] Indices) mesh, int resolution) =>
        MeshDistanceFieldBaker.Bake(mesh.Vertices, mesh.Indices, new() { Resolution = resolution, Parallel = Parallel }).Distances[0];
}

static class Program {
    // In process: BenchmarkDotNet 0.15.8 does not know net11.0 and cannot build a child process for it.
    static void Main(string[] args) =>
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly)
            .Run(args, DefaultConfig.Instance.AddJob(Job.Default.WithToolchain(InProcessEmitToolchain.Instance)));
}
