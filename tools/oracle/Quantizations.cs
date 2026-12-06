// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Geometry.Remeshing;

namespace Geometry.Oracle;

/// <summary>
///     The remesher's quantization (#40): <c>Quantizer.Solve</c> and <c>Quantizer.QuadCount</c>, stage by stage as #54
///     describes, on the layout of every case of <c>Features.cs</c>, built as <c>Layouts.cs</c> builds it: the Sable side
///     reads that layout from <c>layout/{name}.txt</c>, Vixen's, so a difference is the quantizer's own. The quantizer is
///     internal to Vixen, so it is compiled into this assembly (<c>Oracle.csproj</c>); Vixen is not changed.
/// </summary>
/// <remarks>
///     <para>
///         One file per case, <c>quantize/{name}.txt</c>, read by <c>OracleQuantization</c>, one record per line:
///         <c>layout NAME</c>; then per solve <c>solve MODE SCALE</c>, <c>counts ...</c> (one per arc),
///         <c>spokes ...</c> (three per patch, zeros for a four-sided one), <c>deviation D</c>, <c>feasible 0|1</c>,
///         a <c>warning TEXT</c> per warning in order and <c>quads N</c>, the <c>QuadCount</c>. Floats are <c>"R"</c>.
///     </para>
///     <para>
///         The solves: both modes at scale 1 and 0.001, then the brake's scales. <c>Remesher.Braked</c> scales the
///         targets by <c>√(allowed / planned) · ½</c> and re-solves, up to four times; it only acts on a plan far over
///         budget, which none of these is at its own, so the chain is run here against an allowance of a sixteenth of
///         the plan at scale 1, with the brake's own arithmetic, giving the kind of scales the brake produces. Each is
///         solved in both modes. A case whose view is over 3,000 triangles goes to the sweep, as its layout does.
///     </para>
/// </remarks>
static class Quantizations {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        foreach (var (name, mesh, settings, curves) in Features.Cases()) {
            var features = FeatureDetector.Detect(mesh, settings, curves);
            var curvature = CurvatureField.Build(mesh);
            var solved = CrossFieldSolver.Solve(mesh, settings, features, curvature);
            var field = SingularityPass.Place(mesh, settings, features, curvature, solved, out _);
            var density = DensityField.Build(mesh, settings, features, curvature);
            var layout = PatchLayout.Build(mesh, field, features, density, SingularityPass.Extract(mesh, field));
            var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

            text.Append("layout ").Append(name).Append('\n');

            var scales = new List<float> { 1f, 0.001f };
            var planned = Quantizer.QuadCount(layout, Quantizer.Solve(layout));
            var allowed = Math.Max(1L, planned / 16);
            var scale = 1f;

            for (var attempt = 0; attempt < Remesher.BrakeAttempts && planned > allowed; attempt++) {
                scale *= MathF.Sqrt((float)allowed / planned) * 0.5f;
                scales.Add(scale);

                var smaller = Quantizer.Solve(layout, QuantizeMode.Exact, scale);

                if (!smaller.IsFeasible) {
                    break;
                }

                planned = Quantizer.QuadCount(layout, smaller);
            }

            foreach (var each in scales) {
                foreach (var mode in (QuantizeMode[])[QuantizeMode.Exact, QuantizeMode.Approximate]) {
                    Write(text, layout, mode, each);
                }
            }

            (mesh.TriangleCount > 3000 ? sweep : files)[$"quantize/{name}.txt"] = text.ToString();
        }
    }

    static void Write(StringBuilder text, PatchLayout layout, QuantizeMode mode, float scale) {
        var quantization = Quantizer.Solve(layout, mode, scale);

        text.Append("solve ").Append(mode).Append(' ').Append(scale.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
        text.Append("counts");

        foreach (var count in quantization.Counts) {
            text.Append(' ').Append(Int(count));
        }

        text.Append("\nspokes");

        foreach (var (a, b, c) in quantization.Spokes) {
            text.Append(' ').Append(Int(a)).Append(' ').Append(Int(b)).Append(' ').Append(Int(c));
        }

        text.Append("\ndeviation ").Append(quantization.Deviation.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
        text.Append("feasible ").Append(quantization.IsFeasible ? '1' : '0').Append('\n');

        foreach (var warning in quantization.Warnings) {
            text.Append("warning ").Append(warning).Append('\n');
        }

        text.Append("quads ").Append(Quantizer.QuadCount(layout, quantization).ToString(CultureInfo.InvariantCulture)).Append('\n');
    }

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
