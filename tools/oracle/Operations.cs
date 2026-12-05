// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Tests;

namespace Geometry.Oracle;

/// <summary>
///     The modelling verbs of <c>MeshOperations</c> (#17) on the oracle's meshes: extrude (as a region,
///     individually, by zero, along an offset), inset (as a region, individually, past the middle),
///     bevel (one edge, several, three segments), loop cut (one cut slid, three cuts), subdivide (once,
///     twice), bridge, fill (of the mesh with its face 0 deleted, and of edge 0 as it is) and flip (two
///     faces, and all).
/// </summary>
/// <remarks>
///     <para>
///         The inputs are the meshes already in <c>tests/data</c>, read back by the Sable test from
///         there: Vixen's <c>TestShapes</c> (<c>test-shapes/</c>) and every shape at its defaults as
///         built (<c>shapes/{kind}.txt</c>, mesh <c>shape</c>). Each gets two files. The manifest,
///         <c>operations/{name}.txt</c>, one record per line: <c>source PATH MESH</c>, then per case
///         <c>case NAME VERB key=value ...</c> (lists comma-separated, possibly empty; floats as
///         <c>"R"</c>; <c>input=holed</c> starts from the mesh <c>holed</c> of the second file rather than
///         the source), and what the verb gave, <c>made NAME ...</c> (a fill's face, or nothing for
///         −1), and for a bevel <c>unresolved NAME n</c>. The meshes, <c>operations/{name}-meshes.txt</c>,
///         in <c>OracleData</c>'s format without the triangles: <c>holed</c>, and one per case, named as
///         the case.
///     </para>
///     <para>
///         The sphere, capsule, torus and pipe are large (a megabyte or more of results between them),
///         so theirs go to the sweep, which is not committed and which the Sable test's nightly tier
///         reads when it is there.
///     </para>
/// </remarks>
static class Operations {
    static readonly HashSet<ShapeKind> Large = [ShapeKind.Sphere, ShapeKind.Capsule, ShapeKind.Torus, ShapeKind.Pipe];

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        Write(files, "tube-8-3", Run(commit, "test-shapes/tube-8-3.txt", "tube-8-3", static () => TestShapes.Tube()));
        Write(files, "grid-3-3", Run(commit, "test-shapes/grid-3-3.txt", "grid-3-3", static () => TestShapes.Grid()));
        Write(files, "box-1", Run(commit, "test-shapes/box-1.txt", "box-1", static () => TestShapes.Box()));

        foreach (var kind in Enum.GetValues<ShapeKind>()) {
            var name = string.Concat(kind.ToString().Select(static (c, at) => at > 0 && char.IsUpper(c) ? "-" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));

            Write(Large.Contains(kind) ? sweep : files, name, Run(commit, $"shapes/{name}.txt", "shape", () => MeshShapes.Create(kind)));
        }
    }

    static void Write(SortedDictionary<string, string> into, string name, (string Manifest, string Meshes) written) {
        into[$"operations/{name}.txt"] = written.Manifest;
        into[$"operations/{name}-meshes.txt"] = written.Meshes;
    }

    static (string Manifest, string Meshes) Run(string commit, string source, string mesh, Func<EditMesh> make) {
        var manifest = new StringBuilder();
        var meshes = new StringBuilder();
        var header = $"# Vixen {commit}: written by tools/oracle; regenerate, do not edit.\n";

        manifest.Append(header).Append("source ").Append(source).Append(' ').Append(mesh).Append('\n');
        meshes.Append(header);

        var shape = make();
        var faces = shape.FaceCount;
        var edges = shape.Edges.Count;

        var holed = make();

        MeshOperations.Delete(holed, [0]);
        Mesh(meshes, "holed", holed);

        var rim = -1;

        for (var edge = 0; edge < holed.Edges.Count && rim < 0; edge++) {
            if (holed.FacesOf(edge).Length == 1) {
                rim = edge;
            }
        }

        // The face most nearly facing face 0 the other way with as many corners: what a bridge is for.
        var opposite = 1;

        for (var face = 1; face < faces; face++) {
            if (shape.Faces[face].Count == shape.Faces[0].Count
                && (shape.Faces[opposite].Count != shape.Faces[0].Count || Vector3.Dot(shape.Normal(face), shape.Normal(0)) < Vector3.Dot(shape.Normal(opposite), shape.Normal(0)))) {
                opposite = face;
            }
        }

        void Case(string name, string verb, string arguments, Func<EditMesh, IReadOnlyList<int>> run, bool fromHoled = false) {
            var target = make();

            if (fromHoled) {
                MeshOperations.Delete(target, [0]);
            }

            var made = run(target);

            manifest.Append("case ").Append(name).Append(' ').Append(verb).Append(' ').Append(arguments).Append(fromHoled ? " input=holed" : "").Append('\n');
            manifest.Append("made ").Append(name);

            foreach (var face in made) {
                manifest.Append(' ').Append(Int(face));
            }

            manifest.Append('\n');
            Mesh(meshes, name, target);
        }

        void Bevel(string name, int[] chosen, float width, int segments) {
            var unresolved = 0;

            Case(name, "bevel", $"edges={List(chosen)} width={Float(width)} segments={Int(segments)}", target => MeshOperations.Bevel(target, chosen, width, segments, out unresolved));
            manifest.Append("unresolved ").Append(name).Append(' ').Append(Int(unresolved)).Append('\n');
        }

        int[] region = [2, 0, 1, 0, faces + 5];
        int[] three = [0, 1, 2];
        var offset = new Vector3(0.3f, 0.7f, -0.2f);

        Case("extrude-one", "extrude", "faces=0 distance=0.5 individually=false", target => MeshOperations.Extrude(target, [0], 0.5f));
        Case("extrude-region", "extrude", $"faces={List(region)} distance=0.25 individually=false", target => MeshOperations.Extrude(target, region, 0.25f));
        Case("extrude-individually", "extrude", $"faces={List(three)} distance=0.25 individually=true", target => MeshOperations.Extrude(target, three, 0.25f, true));
        Case("extrude-zero", "extrude", $"faces={Int(faces - 1)} distance=0 individually=false", target => MeshOperations.Extrude(target, [faces - 1], 0f));
        Case("extrude-along", "along", $"faces=0,{Int(faces - 1)} offset={Float(offset.X)},{Float(offset.Y)},{Float(offset.Z)}", target => MeshOperations.ExtrudeAlong(target, [0, faces - 1], offset));
        Case("inset-one", "inset", "faces=0 amount=0.1 individually=false", target => MeshOperations.Inset(target, [0], 0.1f));
        Case("inset-region", "inset", $"faces={List(three)} amount=0.05 individually=false", target => MeshOperations.Inset(target, three, 0.05f));
        Case("inset-individually", "inset", $"faces={List(three)} amount=0.05 individually=true", target => MeshOperations.Inset(target, three, 0.05f, true));
        Case("inset-collapse", "inset", $"faces={Int(faces - 1)} amount=50 individually=false", target => MeshOperations.Inset(target, [faces - 1], 50f));
        Bevel("bevel-one", [0], 0.1f, 1);
        Bevel("bevel-several", [0, edges / 2, edges - 1], 0.05f, 1);
        Bevel("bevel-segments", [edges / 3], 0.1f, 3);
        Case("loop-cut", "loop-cut", "edge=0 cuts=1 slide=0.3", target => MeshOperations.LoopCut(target, 0, 1, 0.3f));
        Case("loop-cut-three", "loop-cut", $"edge={Int(edges / 2)} cuts=3 slide=0.5", target => MeshOperations.LoopCut(target, edges / 2, 3));
        Case("subdivide-one", "subdivide", "faces=0 count=1", target => MeshOperations.Subdivide(target, [0]));
        Case("subdivide-twice", "subdivide", $"faces=0,{Int(faces / 2)} count=2", target => MeshOperations.Subdivide(target, [0, faces / 2], 2));
        Case("bridge", "bridge", $"first=0 second={Int(opposite)}", target => MeshOperations.Bridge(target, 0, opposite));
        Case("fill", "fill", $"edge={Int(rim)}", target => Filled(MeshOperations.FillHole(target, rim)), fromHoled: true);
        Case("fill-as-it-is", "fill", "edge=0", target => Filled(MeshOperations.FillHole(target, 0)));
        Case("flip-some", "flip", "faces=0,2", target => [MeshOperations.Flip(target, [0, 2])]);
        Case("flip-all", "flip", "faces=", target => [MeshOperations.Flip(target)]);

        return (manifest.ToString(), meshes.ToString());
    }

    // A fill's face as a list: nothing for −1.
    static IReadOnlyList<int> Filled(int face) => face < 0 ? [] : [face];

    /// <summary>A mesh as <c>OracleWriter.Mesh</c> writes it, less the triangles, which no comparison here reads.</summary>
    static void Mesh(StringBuilder text, string name, EditMesh mesh) {
        text.Append("mesh ").Append(name).Append('\n');
        text.Append("groups ").Append(mesh.GroupSource == MeshGroupSource.Assigned ? "assigned" : "coplanarity").Append('\n');

        foreach (var position in mesh.Positions) {
            text.Append("position ").Append(Float(position.X)).Append(' ').Append(Float(position.Y)).Append(' ').Append(Float(position.Z)).Append('\n');
        }

        for (var at = 0; at < mesh.FaceCount; at++) {
            var face = mesh.Faces[at];

            text.Append("face ").Append(Int(face.Group)).Append(' ').Append(Int(face.Smoothing));

            foreach (var corner in mesh.CornersOf(at)) {
                text.Append(' ').Append(Int(corner));
            }

            text.Append('\n');
        }

        var report = mesh.Validate();

        Line(text, "non-manifold", report.NonManifold.ToArray());
        Line(text, "boundary", report.Boundary.ToArray());
        Line(text, "reversed", report.Reversed.ToArray());
        Line(text, "degenerate", report.Degenerate.ToArray());
        text.Append("orphans ").Append(Int(report.Orphans)).Append('\n');
    }

    static void Line(StringBuilder text, string keyword, int[] values) {
        text.Append(keyword);

        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }

        text.Append('\n');
    }

    static string List(int[] values) => string.Join(',', values.Select(Int));

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
