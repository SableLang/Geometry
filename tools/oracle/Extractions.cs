// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Geometry.Remeshing;

namespace Geometry.Oracle;

/// <summary>
///     The remesher's quad extraction (#41): <c>PatchExtractor.Extract</c>, stage by stage as #54 describes, on the
///     layout of every case of <c>Features.cs</c>, built as <c>Layouts.cs</c> builds it and quantized as
///     <c>Quantizations.cs</c>' first solve (exact, scale 1): the Sable side reads the view and the graph from
///     <c>features/{name}.txt</c>, the layout from <c>layout/{name}.txt</c> and the counts from
///     <c>quantize/{name}.txt</c>, all Vixen's, so a difference is the extraction's own. The extractor and the
///     parameterization are internal to Vixen, so they are compiled into this assembly (<c>Oracle.csproj</c>); Vixen
///     is not changed.
/// </summary>
/// <remarks>
///     <para>
///         One file per case, <c>extract/{name}.txt</c>, read by <c>OracleExtraction</c>, one record per line:
///         <c>input NAME</c>; <c>group-source SOURCE</c>; a <c>position X Y Z</c> per output position;
///         a <c>face GROUP v ...</c> per output face; <c>arc-of ...</c> and <c>source-of ...</c> (one a position);
///         <c>pinned BITS</c> (one word of <c>0</c>s and <c>1</c>s); a <c>samples v ...</c> per arc; per grid a
///         <c>grid PATCH WIDE TALL FIRST FEATURE</c> (the four side flags as one word), its <c>cells v ...</c>
///         (<c>[i][j]</c>, <c>i</c> outer) and, when it took the blend, <c>blended TEXT</c>; and a
///         <c>warning TEXT</c> per warning, in order. Floats are <c>"R"</c>.
///     </para>
///     <para>
///         Only a case whose layout is usable and whose quantization is feasible is extracted, as
///         <c>Remesher.Remesh</c> extracts only those. A record holds every output position, so only
///         <c>RemesherTests.Fixture</c>'s seven (<c>remesher-{name}</c>, 0.3 MB) are committed; the rest (15 MB) go to the
///         sweep.
///     </para>
/// </remarks>
static class Extractions {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        foreach (var (name, mesh, settings, curves) in Features.Cases()) {
            var features = FeatureDetector.Detect(mesh, settings, curves);
            var curvature = CurvatureField.Build(mesh);
            var solved = CrossFieldSolver.Solve(mesh, settings, features, curvature);
            var field = SingularityPass.Place(mesh, settings, features, curvature, solved, out _);
            var density = DensityField.Build(mesh, settings, features, curvature);
            var layout = PatchLayout.Build(mesh, field, features, density, SingularityPass.Extract(mesh, field));
            var quantization = Quantizer.Solve(layout);

            if (!layout.IsUsable || !quantization.IsFeasible) {
                continue;
            }

            var projector = SurfaceProjector.Build([..mesh.Positions], [..mesh.Triangles]);
            var extraction = PatchExtractor.Extract(mesh, features, layout, quantization, projector);
            var output = extraction.Mesh;
            var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

            text.Append("input ").Append(name).Append('\n');
            text.Append("group-source ").Append(output.GroupSource).Append('\n');

            foreach (var position in output.Positions) {
                text.Append("position ").Append(Float(position.X)).Append(' ').Append(Float(position.Y)).Append(' ').Append(Float(position.Z)).Append('\n');
            }

            for (var face = 0; face < output.FaceCount; face++) {
                Ints(text, "face " + Int(output.Faces[face].Group), output.CornersOf(face).ToArray());
            }

            Ints(text, "arc-of", extraction.ArcOf);
            Ints(text, "source-of", extraction.SourceOf);
            text.Append("pinned ").Append(string.Concat(extraction.Pinned.Select(static flag => flag ? '1' : '0'))).Append('\n');

            foreach (var run in extraction.Samples) {
                Ints(text, "samples", run);
            }

            foreach (var grid in extraction.Grids) {
                text.Append("grid ").Append(Int(grid.Patch)).Append(' ').Append(Int(grid.Wide)).Append(' ').Append(Int(grid.Tall)).Append(' ').Append(Int(grid.FirstFace)).Append(' ');
                text.Append(string.Concat(grid.IsFeature.Select(static flag => flag ? '1' : '0'))).Append('\n');
                Ints(text, "cells", grid.Vertices.SelectMany(static column => column));

                if (grid.Blended is { } reason) {
                    text.Append("blended ").Append(reason).Append('\n');
                }
            }

            foreach (var warning in extraction.Warnings) {
                text.Append("warning ").Append(warning).Append('\n');
            }

            (name.StartsWith("remesher-", StringComparison.Ordinal) ? files : sweep)[$"extract/{name}.txt"] = text.ToString();
        }
    }

    static void Ints(StringBuilder text, string keyword, IEnumerable<int> values) {
        text.Append(keyword);

        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }

        text.Append('\n');
    }

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);
}
