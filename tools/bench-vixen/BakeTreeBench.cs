// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Geometry.Remeshing;
using Shapes = Vixen.Rendering.DistanceFields.Tests.Shapes;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="BakeTree" /> on the inputs of <c>benches/BakeTreeBench.sb</c> (#28): the sphere of
///     512 rings and 1,024 segments, and a thousand rays from just off its surface.
/// </summary>
[Config(typeof(InProcessConfig))]
public class BakeTreeBench {
    readonly (Vector3[] Vertices, int[] Indices) sphere = Shapes.Sphere(1f, 512, 1024);
    readonly Vector3[] origins = new Vector3[1000];
    readonly Vector3[] directions = new Vector3[1000];
    BakeTree tree = null!;

    [GlobalSetup]
    public void Setup() {
        tree = new(sphere.Vertices, sphere.Indices);

        // The scatter of the Sable side's rays(), step for step.
        var state = 0x2545_F491u;
        Span<float> values = stackalloc float[3];

        for (var ray = 0; ray < origins.Length; ray++) {
            for (var axis = 0; axis < 3; axis++) {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                values[axis] = (state >> 8) * (1f / 16_777_216) * 2 - 1;
            }

            var at = sphere.Vertices[ray * 7919 % sphere.Vertices.Length];

            origins[ray] = at * 1.0001f;
            directions[ray] = (new Vector3(values[0], values[1], values[2]) - at) * 0.1f;
        }
    }

    /// <summary>
    ///     Vixen builds on every thread there is: 0, as the Sable side has it. It has no degree to take, so its
    ///     serial build is not timed.
    /// </summary>
    [Benchmark]
    [Arguments(0)]
    public int Build(int degree) => new BakeTree(sphere.Vertices, sphere.Indices).TriangleCount + degree;

    [Benchmark]
    public int OccludedThousandRays() {
        var count = 0;

        for (var ray = 0; ray < origins.Length; ray++) {
            count += tree.Occluded(origins[ray], directions[ray]) ? 1 : 0;
        }

        return count;
    }

    [Benchmark]
    public int RaycastThousandRays() {
        var count = 0;

        for (var ray = 0; ray < origins.Length; ray++) {
            count += tree.Raycast(origins[ray], directions[ray]).Triangle >= 0 ? 1 : 0;
        }

        return count;
    }
}
