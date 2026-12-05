// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Tests;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="MeshBoolean" /> on the inputs of <c>benches/MeshBooleanBench.sb</c> (#51): 63
///     successive unions of unit boxes on a half-unit grid, and the 256 sphere cut by a tilted plane.
/// </summary>
[Config(typeof(InProcessConfig))]
public class MeshBooleanBench {
    EditMesh box = null!;
    Vector3[] offsets = [];

    [GlobalSetup]
    public void Setup() {
        box = TestShapes.Box();
        offsets = Inputs.BoxOffsets(64);
    }

    [Benchmark]
    [Arguments("box-chain-64")]
    public int Boolean(string input) {
        var made = new EditMesh(box);

        for (var at = 1; at < offsets.Length; at++) {
            if (MeshBoolean.Apply(made, box, BooleanOperation.Union, Matrix4x4.FromTranslation(offsets[at])) is { } united) {
                made = united;
            }
        }

        return made.FaceCount;
    }
}

/// <summary>The plane cut, which takes seconds: few samples.</summary>
[Config(typeof(SlowConfig))]
public class MeshBooleanCutBench {
    EditMesh sphere = null!;
    Plane plane;

    [GlobalSetup]
    public void Setup() {
        sphere = Inputs.Sphere(256, 256);

        // Through (0, 0.55, 0), a little above the centre, square to (1, 2, 3).
        var normal = Vector3.Normalize(new(1f, 2f, 3f));
        plane = new(normal, -Vector3.Dot(normal, new(0f, 0.55f, 0f)));
    }

    [Benchmark]
    [Arguments("sphere-256")]
    public int PlaneCut(string input) => MeshBoolean.PlaneCut(sphere, plane)?.FaceCount ?? -1;
}
