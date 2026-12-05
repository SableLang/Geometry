// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>CrossFieldSolver.Solve</c> on the input of <c>benches/CrossFieldSolverBench.sb</c> (#38): the
///     sphere of 256 sides and 196 steps, its view built straight from the shape's triangles, at
///     <see cref="RemeshSettings" />' defaults, given its feature graph and curvature, serial (no scheduler). The
///     solver and what it reads are internal to the remesher's project, so they are compiled here
///     (<c>BenchVixen.csproj</c>).
/// </summary>
[Config(typeof(InProcessConfig))]
public class CrossFieldSolverBench {
    ManifoldMesh view = null!;
    RemeshSettings settings = null!;
    FeatureGraph features = null!;
    CurvatureField curvature = null!;

    [GlobalSetup]
    public void Setup() {
        var sphere = Inputs.Sphere(256, 196);
        var triangles = sphere.Triangulate();
        view = ManifoldMesh.Build([..sphere.Positions], triangles, new int[triangles.Length / 3]);
        settings = new();
        features = FeatureDetector.Detect(view, settings);
        curvature = CurvatureField.Build(view);
    }

    [Benchmark]
    [Arguments("sphere-50k")]
    public int Solve(string input) => CrossFieldSolver.Solve(view, settings, features, curvature).Count;
}
