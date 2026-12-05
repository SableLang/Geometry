// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;
using Vixen.Geometry.Remeshing.Tests;

namespace Geometry.Oracle;

/// <summary>
///     The remesher's feature detection (#37): <c>FeatureDetector.Detect</c> on Vixen's own conditioned
///     meshes — <c>FeatureDetectionTests</c>' and <c>FacetedSurfaceTests</c>' fixtures, a sphere, a cylinder,
///     curved guides, and every <c>BrokenMeshes</c> entry conditioned at the defaults. The detector, the
///     graph and the curves are internal to Vixen, so they are compiled into this assembly
///     (<c>Oracle.csproj</c>); Vixen is not changed.
/// </summary>
/// <remarks>
///     <para>
///         One file per case, <c>features/{name}.txt</c>, read by <c>OracleFeatures</c>, one record per line:
///         the input — <c>settings angle creases groups seams border</c> (the switches 0 or 1), the conditioned
///         view as <c>position x y z</c> per vertex, <c>triangles</c>, <c>groups</c> and
///         <c>source coplanarity|assigned</c>, and <c>curve SOURCE STRENGTH x y z ...</c> per curve, the source
///         its flags' integer — then what Vixen made of it: <c>half-sources</c> and <c>half-strength</c> per
///         half-edge, <c>vertex-sources</c> and <c>degree</c> per vertex (each a whole list on one line),
///         <c>corners</c>, <c>pruned CHAINS EDGES</c>, per polyline <c>polyline SOURCES STRENGTH CLOSED</c>
///         followed by its <c>vertices</c> and <c>keys</c>, and <c>tangent x y z</c> per vertex. Floats are
///         <c>"R"</c>.
///     </para>
///     <para>
///         The files of views of more than 3,000 triangles go to the sweep.
///     </para>
/// </remarks>
static class Features {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        foreach (var (name, mesh, settings, curves) in Cases()) {
            var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

            Write(text, mesh, settings, curves, FeatureDetector.Detect(mesh, settings, curves));
            (mesh.TriangleCount > 3000 ? sweep : files)[$"features/{name}.txt"] = text.ToString();
        }
    }

    /// <summary>The cases, in order: also the inputs of the field stage's records (<c>Fields.cs</c>, #38).</summary>
    internal static List<(string Name, ManifoldMesh Mesh, RemeshSettings Settings, IReadOnlyList<FeatureCurve> Curves)> Cases() {
        var cases = new List<(string Name, ManifoldMesh Mesh, RemeshSettings Settings, IReadOnlyList<FeatureCurve> Curves)>();
        var box = Condition(MeshShapes.Create(ShapeKind.Box));

        cases.Add(("box", box, new(), []));
        cases.Add(("box-angle-180", box, new() { FeatureAngle = 180f }, []));
        cases.Add(("box-no-groups", box, new() { KeepGroups = false }, []));
        cases.Add(("box-nothing", box, new() { FeatureAngle = 180f, KeepGroups = false }, []));
        cases.Add(("two-boxes", Condition(BrokenMeshes.SelfIntersecting()), new(), []));
        cases.Add(("stairs", Condition(MeshShapes.Create(ShapeKind.Stairs), 5, 0.15f), new(), []));
        cases.Add(("staircase", Condition(BrokenMeshes.StaircaseSphere(), 5, 0.06f), new(), []));
        cases.Add(("staircase-bare", Condition(BrokenMeshes.StaircaseSphere()), new(), []));

        var sphere = Condition(MeshShapes.Create(ShapeParameters.Default(ShapeKind.Sphere) with { Sides = 40, Steps = 20 }));

        cases.Add(("sphere", sphere, new(), []));
        cases.Add(("cylinder", Condition(MeshShapes.Create(ShapeParameters.Default(ShapeKind.Cylinder) with { Sides = 32 })), new(), []));

        // A guide round the sphere's equator, closed, and one over its top that bends: a loop of soft edges,
        // and chords across a bend the midpoint test has to refuse.
        var radius = (sphere.Bounds.Maximum.X - sphere.Bounds.Minimum.X) * 0.5f;
        var centre = (sphere.Bounds.Minimum + sphere.Bounds.Maximum) * 0.5f;
        var equator = new List<Vector3>();

        for (var step = 0; step <= 24; step++) {
            var angle = MathF.Tau * step / 24;

            equator.Add(centre + new Vector3(MathF.Cos(angle) * radius, 0f, MathF.Sin(angle) * radius));
        }

        var arc = new List<Vector3>();

        for (var step = 0; step <= 6; step++) {
            var angle = MathF.PI * step / 6;

            arc.Add(centre + new Vector3(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius, 0f));
        }

        cases.Add(("sphere-guides", sphere, new(), [new(equator, FeatureSource.Guide, 0.25f), new(arc, FeatureSource.Guide, 2f)]));
        cases.Add(("sphere-crease", sphere, new() { FeatureAngle = 180f }, [new(arc, FeatureSource.Crease, 1f)]));

        var plane = Condition(MeshShapes.Create(ShapeParameters.Default(ShapeKind.Plane) with { Sides = 8, Steps = 8 }));
        var middle = (plane.Bounds.Minimum.Z + plane.Bounds.Maximum.Z) * 0.5f;
        var guide = new FeatureCurve([new(plane.Bounds.Minimum.X, 0f, middle), new(plane.Bounds.Maximum.X, 0f, middle)], FeatureSource.Guide, 0.5f);

        cases.Add(("plane-guide", plane, new() { FreezeBorder = false }, [guide]));
        cases.Add(("plane-crease", plane, new() { FreezeBorder = false }, [guide with { Source = FeatureSource.Crease }]));
        cases.Add(("plane-rim", Condition(MeshShapes.Create(ShapeParameters.Default(ShapeKind.Plane) with { Sides = 6, Steps = 6 })), new(), []));

        var source = CreasedAndSeamed();
        var seams = new RemeshSettings { FeatureAngle = 180f, FreezeBorder = false, KeepUvSeams = true };

        cases.Add(("crease-seam", Condition(source, 2), seams, FeatureCurves.All(source, seams)));

        var assigned = Halved(24, 16);

        assigned.GroupSource = MeshGroupSource.Assigned;
        cases.Add(("halved-assigned", Condition(assigned), new(), []));

        var guessed = Halved(24, 16);

        guessed.GroupSource = MeshGroupSource.Coplanarity;
        cases.Add(("halved-coplanarity", Condition(guessed), new(), []));
        cases.Add(("faceted", Condition(Dome(24, 16, 0.02f)), new(), []));

        foreach (var (name, mesh) in BrokenMeshes.Corpus()) {
            cases.Add(($"broken-{name}", MeshConditioner.Condition(mesh, new(), out _), new(), []));
        }

        // RemesherTests.Fixture's seven at the 400-quad budget, conditioned as RemesherTests.Layout does: the patch
        // layout's own fixtures (#39, Layouts.cs).
        foreach (var (name, fixture) in Layouts.Fixtures()) {
            var budget = new RemeshSettings { TargetQuads = 400 };

            cases.Add(($"remesher-{name}", Layouts.Condition(fixture, budget), budget, FeatureCurves.All(fixture, budget)));
        }

        return cases;
    }

    static ManifoldMesh Condition(EditMesh source, int rounds = 0, float target = 0f) =>
        MeshConditioner.Condition(source, new() { PreRemeshIterations = rounds }, out _, target);

    static void Write(StringBuilder text, ManifoldMesh mesh, RemeshSettings settings, IReadOnlyList<FeatureCurve> curves, FeatureGraph graph) {
        text.Append("settings ").Append(Float(settings.FeatureAngle))
            .Append(' ').Append(Bit(settings.KeepCreases)).Append(' ').Append(Bit(settings.KeepGroups))
            .Append(' ').Append(Bit(settings.KeepUvSeams)).Append(' ').Append(Bit(settings.FreezeBorder)).Append('\n');

        foreach (var position in mesh.Positions) {
            Vector(text, "position", position);
        }

        Ints(text, "triangles", mesh.Triangles.ToArray());
        Ints(text, "groups", Enumerable.Range(0, mesh.TriangleCount).Select(mesh.Group));
        text.Append("source ").Append(mesh.GroupSource == MeshGroupSource.Assigned ? "assigned" : "coplanarity").Append('\n');

        foreach (var curve in curves) {
            text.Append("curve ").Append(Int((int)curve.Source)).Append(' ').Append(Float(curve.Strength));

            foreach (var point in curve.Points) {
                text.Append(' ').Append(Float(point.X)).Append(' ').Append(Float(point.Y)).Append(' ').Append(Float(point.Z));
            }

            text.Append('\n');
        }

        var halves = Enumerable.Range(0, mesh.Triangles.Length).ToArray();
        var vertices = Enumerable.Range(0, mesh.VertexCount).ToArray();

        Ints(text, "half-sources", halves.Select(half => (int)graph.EdgeSource(half)));
        text.Append("half-strength");

        foreach (var half in halves) {
            text.Append(' ').Append(Float(graph.EdgeStrength(half)));
        }

        text.Append('\n');
        Ints(text, "vertex-sources", VertexSources(mesh, graph).Select(static flags => (int)flags));
        Ints(text, "degree", vertices.Select(graph.Degree));
        Ints(text, "corners", graph.Corners);
        text.Append("pruned ").Append(Int(graph.PrunedChains)).Append(' ').Append(Int(graph.PrunedEdges)).Append('\n');

        foreach (var chain in graph.Polylines) {
            text.Append("polyline ").Append(Int((int)chain.Sources)).Append(' ').Append(Float(chain.Strength)).Append(' ').Append(Bit(chain.IsClosed)).Append('\n');
            Ints(text, "vertices", chain.Vertices);
            Ints(text, "keys", chain.Keys);
        }

        foreach (var vertex in vertices) {
            Vector(text, "tangent", graph.Tangent(vertex));
        }
    }

    // The graph keeps its per-vertex flags private: they are the union over each vertex's canonical feature
    // half-edges, recomputed here from the public per-half queries as the detector's Vertices does.
    static FeatureSource[] VertexSources(ManifoldMesh mesh, FeatureGraph graph) {
        var flags = new FeatureSource[mesh.VertexCount];

        for (var half = 0; half < mesh.Triangles.Length; half++) {
            var twin = mesh.Twin(half);

            if (!graph.IsFeatureEdge(half) || (twin >= 0 && twin < half)) {
                continue;
            }

            flags[mesh.Triangles[half]] |= graph.EdgeSource(half);
            flags[mesh.Triangles[ManifoldMesh.Next(half)]] |= graph.EdgeSource(half);
        }

        return flags;
    }

    /// <summary>FeatureDetectionTests' crease-and-seam source: an 8 × 8 plane, half in smoothing group 1, with a u seam.</summary>
    static EditMesh CreasedAndSeamed() {
        var source = MeshShapes.Create(ShapeParameters.Default(ShapeKind.Plane) with { Sides = 8, Steps = 8 });
        var box = source.Bounds;
        var middle = (box.Minimum.X + box.Maximum.X) * 0.5f;

        for (var face = 0; face < source.FaceCount; face++) {
            var centre = Vector3.Zero;

            foreach (var corner in source.CornersOf(face)) {
                centre += source.Positions[corner];
            }

            if (centre.X / source.CornersOf(face).Length > middle) {
                source.SetSmoothing(face, 1);
            }
        }

        var coordinates = new Vector2[source.CornerCount];

        for (var face = 0; face < source.FaceCount; face++) {
            var entry = source.Faces[face];
            var corners = source.CornersOf(face);
            var side = source.Faces[face].Smoothing == 1 ? 1f : 0f;

            for (var corner = 0; corner < corners.Length; corner++) {
                coordinates[entry.Start + corner] = new(side, source.Positions[corners[corner]].Z);
            }
        }

        source.SetTexCoords(coordinates);
        return source;
    }

    /// <summary>FacetedSurfaceTests.Halved: the smooth dome, grouped 3 and 7 by side of x = 0.</summary>
    static EditMesh Halved(int around, int up) {
        var mesh = Dome(around, up, 0f);

        for (var face = 0; face < mesh.FaceCount; face++) {
            var middle = Vector3.Zero;

            foreach (var corner in mesh.CornersOf(face)) {
                middle += mesh.Positions[corner];
            }

            mesh.SetGroup(face, middle.X < 0f ? 3 : 7);
        }

        return mesh;
    }

    /// <summary>FacetedSurfaceTests.Dome, as it is.</summary>
    static EditMesh Dome(int around, int up, float roughness) {
        var positions = new List<Vector3>();
        var indices = new List<int>();

        for (var ring = 0; ring <= up; ring++) {
            var phi = MathF.PI * 0.5f * ring / up;

            for (var step = 0; step < around; step++) {
                var theta = MathF.Tau * step / around;
                var noise = ((ring * 73856093) ^ (step * 19349663) ^ ((ring + step) * 83492791)) & 0xFFFF;
                var rough = 1f + roughness * noise / 0xFFFF;

                positions.Add(rough * new Vector3(MathF.Cos(theta) * MathF.Cos(phi), MathF.Sin(phi), MathF.Sin(theta) * MathF.Cos(phi)));
            }
        }

        for (var ring = 0; ring < up; ring++) {
            for (var step = 0; step < around; step++) {
                var next = (step + 1) % around;
                var low = ring * around;
                var high = (ring + 1) * around;

                indices.AddRange([low + step, high + step, high + next]);
                indices.AddRange([low + step, high + next, low + next]);
            }
        }

        return EditMesh.FromTriangles([..positions], [..indices]);
    }

    static void Vector(StringBuilder text, string keyword, Vector3 value) =>
        text.Append(keyword).Append(' ').Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append(' ').Append(Float(value.Z)).Append('\n');

    static void Ints(StringBuilder text, string keyword, IEnumerable<int> values) {
        text.Append(keyword);

        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }

        text.Append('\n');
    }

    static string Bit(bool value) => value ? "1" : "0";

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
