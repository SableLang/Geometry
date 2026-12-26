// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.Oracle;

/// <summary>
///     The remesher's own atlas (#43): <c>LayoutAtlas</c> on the extraction <c>Extractions.cs</c> records for
///     <c>RemesherTests.Fixture</c>'s seven, so that the Sable side starts from Vixen's grids. It is internal to Vixen
///     and so compiled into this assembly (<c>Oracle.csproj</c>); its <c>Merge</c> is private and reached by reflection.
/// </summary>
/// <remarks>
///     One file per fixture, <c>atlas/remesher-{name}.txt</c>, one record per line. For each seam budget a
///     <c>budget B CHARTS RATIO</c>, a <c>chart C A B C D X Y</c> per grid (its chart, and the placement
///     <c>(A·i + B·j + X, C·i + D·j + Y)</c>), and for the default budget a <c>uv U V</c> per corner of the packed
///     output. Floats are <c>"R"</c>.
/// </remarks>
static class Atlases {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        foreach (var (name, mesh, settings, curves) in Features.Cases()) {
            if (!name.StartsWith("remesher-", StringComparison.Ordinal)) {
                continue;
            }

            var features = FeatureDetector.Detect(mesh, settings, curves);
            var curvature = CurvatureField.Build(mesh);
            var solved = CrossFieldSolver.Solve(mesh, settings, features, curvature);
            var field = SingularityPass.Place(mesh, settings, features, curvature, solved, out _);
            var density = DensityField.Build(mesh, settings, features, curvature);
            var layout = PatchLayout.Build(mesh, field, features, density, SingularityPass.Extract(mesh, field));
            var projector = SurfaceProjector.Build([..mesh.Positions], [..mesh.Triangles]);
            var extraction = PatchExtractor.Extract(mesh, features, layout, Quantizer.Solve(layout), projector);
            var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

            foreach (var budget in (float[])[0.05f, 0f, 1f]) {
                var atlas = new AtlasSettings { SeamBudget = budget };
                var result = LayoutAtlas.Build(extraction.Mesh, extraction.Grids, atlas);

                text.Append("budget ").Append(Float(budget)).Append(' ').Append(Int(result.Charts)).Append(' ').Append(Float(result.SeamRatio)).Append('\n');

                object?[] arguments = [
                    extraction.Grids,
                    Call("Locals", new object[] { extraction.Grids }),
                    Call("Seams", extraction.Mesh, extraction.Grids),
                    Call("Cells", extraction.Mesh, extraction.Grids),
                    atlas,
                    Call("TotalLength", extraction.Mesh),
                    null
                ];

                var charts = (int[])Method("Merge").Invoke(null, arguments)!;
                var at = 0;

                foreach (var placement in (IEnumerable)arguments[6]!) {
                    text.Append("chart ").Append(Int(charts[at++]));

                    foreach (var part in (string[])["A", "B", "C", "D", "X", "Y"]) {
                        text.Append(' ').Append(Int((int)placement.GetType().GetProperty(part)!.GetValue(placement)!));
                    }

                    text.Append('\n');
                }

                if (budget == 0.05f) {
                    foreach (var coordinate in extraction.Mesh.TexCoords) {
                        text.Append("uv ").Append(Float(coordinate.X)).Append(' ').Append(Float(coordinate.Y)).Append('\n');
                    }
                }
            }

            files[$"atlas/{name}.txt"] = text.ToString();
        }
    }

    static MethodInfo Method(string name) => typeof(LayoutAtlas).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!;

    static object Call(string name, params object[] arguments) => Method(name).Invoke(null, arguments)!;

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);
}
