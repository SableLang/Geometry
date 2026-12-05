// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using BenchmarkDotNet.Attributes;
using Vixen.Rendering.VirtualGeometry;
using Simplifier = Vixen.Geometry.MeshSimplifier;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="MeshletBuilder" /> on the inputs of <c>benches/MeshletBuilderBench.sb</c> (#58): the
///     unit spheres of its README's table (<c>Shapes.Sphere</c> at 4, 5 and 6 subdivisions: 5,120, 20,480
///     and 81,920 triangles) at the default settings, and the middle one sequentially. Seconds an operation,
///     so one invocation an iteration.
/// </summary>
[Config(typeof(SlowConfig))]
public class MeshletBuilderBench {
    readonly Dictionary<string, MeshletBuildInput> inputs = [];

    [GlobalSetup]
    public void Setup() {
        foreach (var (name, subdivisions) in (ReadOnlySpan<(string, int)>)[("sphere-5120", 4), ("sphere-20480", 5), ("sphere-81920", 6)]) {
            inputs[name] = Shapes.Sphere(subdivisions);
            Console.WriteLine($"// MeshletBuilderBench {name}: {Levels(MeshletBuilder.Build(inputs[name]))}");
        }
    }

    /// <summary>The level count and the triangles at each level, as the Sable bench's check has them.</summary>
    internal static string Levels(MeshletMesh mesh) {
        var triangles = new int[mesh.LevelCount];

        foreach (var meshlet in mesh.Meshlets) {
            triangles[meshlet.Level] += meshlet.TriangleCount;
        }

        return $"levels {mesh.LevelCount}: {string.Join(' ', triangles)}";
    }

    [Benchmark]
    [Arguments("sphere-5120")]
    [Arguments("sphere-20480")]
    [Arguments("sphere-81920")]
    public int Build(string input) => MeshletBuilder.Build(inputs[input]).Meshlets.Length;

    [Benchmark]
    [Arguments("sphere-20480")]
    public int BuildSequential(string input) => MeshletBuilder.Build(inputs[input], new() { Parallel = false }).Meshlets.Length;
}

/// <summary>
///     Vixen's <see cref="MeshletValidator" /> on the built DAGs of the README's spheres, and its
///     <c>GraphPartitioner</c> (internal, reached by reflection: <c>Topology.FromPairs</c> builds the graph in
///     Vixen's own assembly) on a 256 × 256 lattice cut into 512 parts.
/// </summary>
[Config(typeof(InProcessConfig))]
public class MeshletValidatorBench {
    readonly Dictionary<string, (MeshletBuildInput Mesh, MeshletMesh Built)> dags = [];
    object? lattice;
    MethodInfo? partition;

    [GlobalSetup]
    public void Setup() {
        foreach (var (name, subdivisions) in (ReadOnlySpan<(string, int)>)[("sphere-5120", 4), ("sphere-20480", 5), ("sphere-81920", 6)]) {
            var mesh = Shapes.Sphere(subdivisions);

            dags[name] = (mesh, MeshletBuilder.Build(mesh));
        }

        var assembly = typeof(MeshletBuilder).Assembly;
        const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const int side = 256;
        var pairs = new Dictionary<long, int>();

        for (var y = 0; y < side; y++) {
            for (var x = 0; x < side; x++) {
                var node = y * side + x;

                if (x + 1 < side) {
                    pairs[Simplifier.EdgeKey(node, node + 1)] = 1;
                }

                if (y + 1 < side) {
                    pairs[Simplifier.EdgeKey(node, node + side)] = 1;
                }
            }
        }

        lattice = assembly.GetType("Vixen.Rendering.VirtualGeometry.Topology")!.GetMethod("FromPairs", flags)!.Invoke(null, [side * side, pairs]);
        partition = assembly.GetType("Vixen.Rendering.VirtualGeometry.GraphPartitioner")!.GetMethod("Partition", flags)!;
    }

    [Benchmark]
    [Arguments("sphere-5120")]
    [Arguments("sphere-20480")]
    [Arguments("sphere-81920")]
    public int Validate(string input) => MeshletValidator.Validate(dags[input].Built, dags[input].Mesh).Count;

    [Benchmark]
    [Arguments("lattice-256")]
    public int Partition(string input) => ((int[])partition!.Invoke(null, [lattice, 512])!).Length;
}
