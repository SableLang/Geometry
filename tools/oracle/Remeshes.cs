// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Geometry.Remeshing;

namespace Geometry.Oracle;

/// <summary>
///     Whole remeshes (#42): the report of Vixen's public <c>Remesher.Remesh</c> on <c>RemesherTests.Fixture</c>'s seven
///     (<see cref="Layouts.Fixtures" />) at three budgets. The port's stages differ from Vixen's by decision, so its
///     reports are compared by what must hold of both, and not number by number (#54).
/// </summary>
/// <remarks>
///     One file, <c>remesh/reports.txt</c>, one record per line: <c>input NAME BUDGET</c>; <c>faces QUADS OTHERS</c>;
///     <c>solid 0|1</c>; <c>singularities COUNT INDEX-SUM ON-FEATURES</c>; <c>deviation MAX MEAN</c>;
///     <c>jacobian WORST</c>; <c>feature-error E</c>; <c>stages N ...</c>, the elements of each in order; and a
///     <c>warning TEXT</c> per warning. Floats are <c>"R"</c>. The time of each stage is left out.
/// </remarks>
static class Remeshes {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        foreach (var (name, source) in Layouts.Fixtures()) {
            foreach (var budget in new[] { 200, 400, 2000 }) {
                Remesher.Remesh(source, new() { TargetQuads = budget }, out var report);

                Line(text, "input", name, Int(budget));
                Line(text, "faces", Int(report.QuadCount), Int(report.NonQuadCount));
                Line(text, "solid", report.Mesh.IsSolid ? "1" : "0");
                Line(
                    text,
                    "singularities",
                    Int(report.Singularities.Count),
                    Int(report.Singularities.Sum(static entry => entry.Index)),
                    Int(report.SingularitiesOnFeatures)
                );
                Line(text, "deviation", Float(report.MaxDeviation), Float(report.MeanDeviation));
                Line(text, "jacobian", Float(report.MinScaledJacobian));
                Line(text, "feature-error", Float(report.FeatureReproductionError));
                Line(text, "stages", [.. report.Stages.Select(static stage => Int(stage.Elements))]);

                foreach (var warning in report.Warnings) {
                    Line(text, "warning", warning);
                }
            }
        }

        files["remesh/reports.txt"] = text.ToString();
    }

    static void Line(StringBuilder text, string keyword, params string[] values) =>
        text.Append(keyword).Append(' ').AppendJoin(' ', values).Append('\n');

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);
}
