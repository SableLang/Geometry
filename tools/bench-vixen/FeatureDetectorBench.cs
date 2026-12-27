// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>FeatureDetector.Detect</c> on the input of <c>benches/FeatureDetectorBench.sb</c> (#51, #324): a sphere
///     of 16,128 triangles with a guide of so many points round its equator. Internal to the remesher's project, so
///     compiled here (<c>BenchVixen.csproj</c>).
/// </summary>
[Config(typeof(SlowConfig))]
public class FeatureDetectorBench {
    ManifoldMesh mesh = null!;
    readonly Dictionary<int, FeatureCurve> guides = [];

    [GlobalSetup]
    public void Setup() {
        var sphere = Inputs.Sphere(128, 64);
        var indices = sphere.Triangulate();
        mesh = ManifoldMesh.Build([..sphere.Positions], indices, new int[indices.Length / 3]);
        var bounds = mesh.Bounds;
        var middle = (bounds.Minimum + bounds.Maximum) * 0.5f;
        var radius = (bounds.Maximum.X - bounds.Minimum.X) * 0.5f;

        foreach (var points in (int[])[1000, 8000]) {
            var ring = new Vector3[points + 1];

            for (var at = 0; at <= points; at++) {
                var turn = 2f * MathF.PI * at / points;
                ring[at] = middle + new Vector3(MathF.Cos(turn), 0f, MathF.Sin(turn)) * radius;
            }

            guides[points] = new(ring, FeatureSource.Guide, 1f);
        }
    }

    [Benchmark]
    [Arguments(1000)]
    [Arguments(8000)]
    public int DetectAlongGuide(int points) => FeatureDetector.Detect(mesh, new(), [guides[points]]).Polylines.Count;
}
