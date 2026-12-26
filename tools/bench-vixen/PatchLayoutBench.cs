// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>PatchLayout.Build</c> on the inputs of <c>benches/PatchLayoutBench.sb</c> (#39): a sphere of 128 sides
///     and 98 steps, its view built straight from the shape's triangles, at
///     <see cref="RemeshSettings" />' defaults, given its feature graph, its solved (serial) and placed field, its
///     density and its singularities. The layout and what it reads are internal to the remesher's project, so they
///     are compiled here (<c>BenchVixen.csproj</c>).
/// </summary>
[Config(typeof(InProcessConfig))]
public class PatchLayoutBench {
    readonly Dictionary<string, (ManifoldMesh View, CrossField Field, FeatureGraph Features, DensityField Density, List<FieldSingularity> Singularities)> inputs = new();

    [GlobalSetup]
    public void Setup() {
        inputs["sphere-25k"] = Prepare(View(Inputs.Sphere(128, 98)));
        inputs["difference-25k"] = Prepare(Difference());

        foreach (var (name, (view, field, features, density, singularities)) in inputs) {
            if (!PatchLayout.Build(view, field, features, density, singularities).IsUsable) {
                throw new InvalidOperationException($"{name} is not laid out, so there is nothing to time");
            }
        }
    }

    internal static ManifoldMesh View(EditMesh shape) {
        var triangles = shape.Triangulate();

        return ManifoldMesh.Build([..shape.Positions], triangles, new int[triangles.Length / 3]);
    }

    /// <summary><c>RemesherTests.Fixture</c>'s difference, conditioned to 25,000 triangles.</summary>
    internal static ManifoldMesh Difference() => MeshConditioner.Condition(RemesherBench.Difference(), new(), out _, 0.045f);

    static (ManifoldMesh, CrossField, FeatureGraph, DensityField, List<FieldSingularity>) Prepare(ManifoldMesh view) {
        var settings = new RemeshSettings();
        var features = FeatureDetector.Detect(view, settings);
        var curvature = CurvatureField.Build(view);
        var field = SingularityPass.Place(view, settings, features, curvature, CrossFieldSolver.Solve(view, settings, features, curvature), out _);

        return (view, field, features, DensityField.Build(view, settings, features, curvature), SingularityPass.Extract(view, field));
    }

    [Benchmark]
    [Arguments("sphere-25k")]
    [Arguments("difference-25k")]
    public int Build(string input) {
        var (view, field, features, density, singularities) = inputs[input];

        return PatchLayout.Build(view, field, features, density, singularities).Patches.Count;
    }
}
