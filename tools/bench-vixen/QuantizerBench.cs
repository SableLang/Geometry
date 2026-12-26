// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>Quantizer.Solve</c>, exact, on the inputs of <c>benches/QuantizerBench.sb</c> (#40): the patch layouts
///     of a sphere of 128 sides and 98 steps, laid out as <see cref="PatchLayoutBench" />
///     lays it out, at <see cref="RemeshSettings" />' defaults. The quantizer is internal to the remesher's project, so it
///     is compiled here (<c>BenchVixen.csproj</c>).
/// </summary>
[Config(typeof(InProcessConfig))]
public class QuantizerBench {
    readonly Dictionary<string, PatchLayout> layouts = new();

    [GlobalSetup]
    public void Setup() {
        layouts["sphere-25k"] = Prepare(PatchLayoutBench.View(Inputs.Sphere(128, 98)));
        layouts["difference-25k"] = Prepare(PatchLayoutBench.Difference());

        if (layouts.Any(static entry => !entry.Value.IsUsable)) {
            throw new InvalidOperationException("a layout is not usable, so there is nothing to time");
        }
    }

    static PatchLayout Prepare(ManifoldMesh view) {
        var settings = new RemeshSettings();
        var features = FeatureDetector.Detect(view, settings);
        var curvature = CurvatureField.Build(view);
        var field = SingularityPass.Place(view, settings, features, curvature, CrossFieldSolver.Solve(view, settings, features, curvature), out _);

        return PatchLayout.Build(view, field, features, DensityField.Build(view, settings, features, curvature), SingularityPass.Extract(view, field));
    }

    [Benchmark]
    [Arguments("sphere-25k")]
    [Arguments("difference-25k")]
    public int Quantize(string input) => Quantizer.Solve(layouts[input]).Counts.Count;
}
