// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;
using Vixen.Geometry.Remeshing.Tests;

namespace Geometry.Oracle;

/// <summary>
///     The remesher's patch layout (#39): <c>SeparatrixTracer.SeedsOf</c> and <c>Trace</c> and <c>PatchLayout.Build</c>,
///     stage by stage as #54 describes, on every case of <c>Features.cs</c>: the Sable side reads the view and the
///     graph from <c>features/{name}.txt</c> and the placed field, its singularities and the density targets from
///     <c>fields/{name}.txt</c>, all Vixen's, so a difference is the layout's own. The two types are internal to Vixen,
///     so they are compiled into this assembly (<c>Oracle.csproj</c>); Vixen is not changed.
/// </summary>
/// <remarks>
///     <para>
///         One file per case, <c>layout/{name}.txt</c>, read by <c>OracleLayout</c>, one record per line:
///         <c>input NAME</c>; the tracer's first pass, on the feature edges and open rims as <c>Build</c> starts it —
///         <c>seeds ...</c>, a <c>curve STOP v ...</c> per kept curve and <c>traced-exhausted N</c>; then the layout —
///         <c>cut BITS</c> and <c>split BITS</c> (one <c>0</c> or <c>1</c> a half-edge or vertex, as one word),
///         <c>arc FEATURE LENGTH TARGET v ...</c> per arc, <c>patch t ...</c> per patch followed by a <c>side</c> per
///         side (each use its arc, <c>~</c> before it when reversed), <c>warning TEXT</c> per warning, in order,
///         <c>exhausted N</c> and <c>usable 0|1</c>. Floats are <c>"R"</c>.
///     </para>
///     <para>
///         The cases include <c>RemesherTests.Fixture</c>'s seven at its 400-quad budget, conditioned as
///         <c>RemesherTests.Layout</c> does (<see cref="Fixtures" />, added to <c>Features.Cases</c> as
///         <c>remesher-{name}</c>). A case whose view is over 3,000 triangles goes to the sweep, as its input does.
///     </para>
/// </remarks>
static class Layouts {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        foreach (var (name, mesh, settings, curves) in Features.Cases()) {
            var features = FeatureDetector.Detect(mesh, settings, curves);
            var curvature = CurvatureField.Build(mesh);
            var solved = CrossFieldSolver.Solve(mesh, settings, features, curvature);
            var field = SingularityPass.Place(mesh, settings, features, curvature, solved, out _);
            var density = DensityField.Build(mesh, settings, features, curvature);
            var singularities = SingularityPass.Extract(mesh, field);
            var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

            text.Append("input ").Append(name).Append('\n');

            // The tracer alone, on the cut Build starts from.
            var cut = new bool[mesh.Triangles.Length];

            for (var half = 0; half < cut.Length; half++) {
                cut[half] = features.IsFeatureEdge(half) || mesh.Twin(half) < 0;
            }

            var seeds = SeparatrixTracer.SeedsOf(mesh, singularities);
            var traced = SeparatrixTracer.Trace(mesh, field, features, seeds, cut, out var exhausted);

            Ints(text, "seeds", seeds);

            foreach (var curve in traced) {
                Ints(text, "curve " + curve.Stop, curve.Vertices);
            }

            text.Append("traced-exhausted ").Append(Int(exhausted)).Append('\n');

            var layout = PatchLayout.Build(mesh, field, features, density, singularities);

            Bits(text, "cut", layout.Cut);
            Bits(text, "split", layout.Split);

            foreach (var arc in layout.Arcs) {
                text.Append("arc ").Append(arc.IsFeature ? '1' : '0').Append(' ').Append(Float(arc.Length)).Append(' ').Append(Float(arc.Target));

                foreach (var vertex in arc.Vertices) {
                    text.Append(' ').Append(Int(vertex));
                }

                text.Append('\n');
            }

            foreach (var patch in layout.Patches) {
                Ints(text, "patch", patch.Triangles);

                foreach (var side in patch.Sides) {
                    text.Append("side");

                    foreach (var use in side) {
                        text.Append(' ').Append(use.Reversed ? "~" : "").Append(Int(use.Arc));
                    }

                    text.Append('\n');
                }
            }

            foreach (var warning in layout.Warnings) {
                text.Append("warning ").Append(warning).Append('\n');
            }

            text.Append("exhausted ").Append(Int(layout.Exhausted)).Append('\n');
            text.Append("usable ").Append(layout.IsUsable ? '1' : '0').Append('\n');
            (mesh.TriangleCount > 3000 ? sweep : files)[$"layout/{name}.txt"] = text.ToString();
        }
    }

    /// <summary><c>RemesherTests.Fixture</c>'s seven sources, by name.</summary>
    internal static IEnumerable<(string Name, EditMesh Source)> Fixtures() {
        yield return ("box", MeshShapes.Create(ShapeKind.Box));
        yield return ("sphere", MeshShapes.Create(ShapeParameters.Default(ShapeKind.Sphere) with { Sides = 24, Steps = 12 }));
        yield return ("cylinder", MeshShapes.Create(ShapeParameters.Default(ShapeKind.Cylinder) with { Sides = 16 }));
        yield return ("stairs", MeshShapes.Create(ShapeKind.Stairs));
        yield return ("plate", FieldFixtures.Plate(5, 5, [(2, 2)]));
        yield return ("union", Boolean(BooleanOperation.Union));
        yield return ("difference", Boolean(BooleanOperation.Difference));
    }

    /// <summary><c>RemesherTests.Layout</c>'s conditioning: Vixen's default, aimed at the 400-quad edge length.</summary>
    internal static ManifoldMesh Condition(EditMesh source, RemeshSettings settings) {
        var soup = TriangleSoup.From(source);
        var area = 0f;

        for (var triangle = 0; triangle < soup.TriangleCount; triangle++) {
            area += soup.Area(triangle);
        }

        return MeshConditioner.Condition(source, settings.Conditioning, out _, MathF.Sqrt(area / settings.TargetQuads));
    }

    static EditMesh Boolean(BooleanOperation operation) =>
        MeshBoolean.Apply(
            MeshShapes.Create(ShapeKind.Box),
            MeshShapes.Create(ShapeKind.Box),
            operation,
            Matrix4x4.FromTranslation(new(0.6f, 0.4f, 0.3f))
        )
        ?? throw new InvalidOperationException("The boolean fixture came back empty.");

    static void Ints(StringBuilder text, string keyword, IEnumerable<int> values) {
        text.Append(keyword);

        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }

        text.Append('\n');
    }

    static void Bits(StringBuilder text, string keyword, bool[] values) {
        text.Append(keyword).Append(' ');

        foreach (var value in values) {
            text.Append(value ? '1' : '0');
        }

        text.Append('\n');
    }

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
