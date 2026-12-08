// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>PatchExtractor.Extract</c> on the input of <c>benches/PatchExtractorBench.sb</c> (#41): the patch
///     layout of a sphere of 128 sides and 98 steps, laid out as <see cref="QuantizerBench" /> lays it out at
///     <see cref="RemeshSettings" />' defaults, quantized exactly. The extractor and its parameterization are internal to
///     the remesher's project, so they are compiled here (<c>BenchVixen.csproj</c>).
/// </summary>
[Config(typeof(InProcessConfig))]
public class PatchExtractorBench {
    ManifoldMesh view = null!;
    FeatureGraph features = null!;
    PatchLayout layout = null!;
    Quantization quantization = null!;
    SurfaceProjector projector = null!;

    [GlobalSetup]
    public void Setup() {
        var shape = Inputs.Sphere(128, 98);
        var triangles = shape.Triangulate();

        view = ManifoldMesh.Build([..shape.Positions], triangles, new int[triangles.Length / 3]);

        var settings = new RemeshSettings();

        features = FeatureDetector.Detect(view, settings);

        var curvature = CurvatureField.Build(view);
        var field = SingularityPass.Place(view, settings, features, curvature, CrossFieldSolver.Solve(view, settings, features, curvature), out _);

        layout = PatchLayout.Build(view, field, features, DensityField.Build(view, settings, features, curvature), SingularityPass.Extract(view, field));
        quantization = Quantizer.Solve(layout);
        projector = SurfaceProjector.Build([..view.Positions], [..view.Triangles]);
    }

    [Benchmark]
    [Arguments("sphere-25k")]
    public int Extract(string input) => PatchExtractor.Extract(view, features, layout, quantization, projector).Mesh.FaceCount;
}
