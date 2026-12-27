// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>SurfaceProjector</c> on the inputs of <c>benches/SurfaceProjectorBench.sb</c> (#51, #130): a query a
///     vertex of a sphere, alone and with a ground quad 1000 across below it, and building over a slanted rod of long
///     thin triangles. Internal to the remesher's project, so compiled here (<c>BenchVixen.csproj</c>).
/// </summary>
[Config(typeof(SlowConfig))]
public class SurfaceProjectorBench {
    Vector3[] queries = [];
    SurfaceProjector sphere = null!;
    SurfaceProjector grounded = null!;

    [GlobalSetup]
    public void Setup() {
        var (positions, triangles) = Inputs.Soup(Inputs.Sphere(128, 128));
        var first = positions.Length;

        queries = positions;
        sphere = SurfaceProjector.Build(positions, triangles);
        grounded = SurfaceProjector.Build(
            [..positions, new(-500f, -2f, -500f), new(500f, -2f, -500f), new(500f, -2f, 500f), new(-500f, -2f, 500f)],
            [..triangles, first, first + 1, first + 2, first, first + 2, first + 3]
        );
    }

    [Benchmark]
    public int ProjectSphere() => Off(sphere);

    [Benchmark]
    public int ProjectSphereOverGround() => Off(grounded);

    int Off(SurfaceProjector projector) {
        var count = 0;

        foreach (var query in queries) {
            count += projector.Distance(query * 1.01f) > 0f ? 1 : 0;
        }

        return count;
    }
}

/// <summary>The rod of the same file, a tube of one ring turned along (1, 1, 1).</summary>
[Config(typeof(SlowConfig))]
public class SurfaceProjectorRodBench {
    readonly Dictionary<int, (Vector3[] Positions, int[] Triangles)> rods = [];

    [GlobalSetup]
    public void Setup() {
        var turn = Quaternion.FromToRotation(Vector3.UnitY, Vector3.Normalize(Vector3.One));

        foreach (var count in (int[])[4000, 16000]) {
            var sides = count / 2;
            var positions = new Vector3[2 * sides];
            var triangles = new List<int>();

            for (var at = 0; at < positions.Length; at++) {
                var angle = (float)(at % sides) / sides * MathF.Tau;
                positions[at] = Quaternion.Transform(new Vector3(MathF.Cos(angle), at / sides * 10f, MathF.Sin(angle)), turn);
            }

            for (var side = 0; side < sides; side++) {
                var next = (side + 1) % sides;
                triangles.AddRange([side, next, side + sides, next, next + sides, side + sides]);
            }

            rods[count] = (positions, [..triangles]);
        }
    }

    [Benchmark]
    [Arguments(4000)]
    [Arguments(16000)]
    public bool BuildSlantedRod(int count) => SurfaceProjector.Build(rods[count].Positions, rods[count].Triangles).IsEmpty;
}
