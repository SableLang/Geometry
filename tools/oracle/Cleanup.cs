// SPDX-License-Identifier: Apache-2.0

using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Tests;
using static Geometry.Oracle.Text;

namespace Geometry.Oracle;

/// <summary>
///     The rest of <c>MeshOperations</c> (#18) on the oracle's meshes: knife (one cut, a stroke with a
///     repeated face and a face out of range, corner to corner, refused cuts, and the refused cut that
///     leaves a position behind), weld (an edge, to a point, two far positions), merge by distance
///     (fine and coarse), dissolve (one edge, several), delete, stitch (as it is, and with positions
///     added on edges, two of them coincident), compact (as it is, and after a delete), detach (moved
///     and copied) and append (onto itself, and into an empty mesh).
/// </summary>
/// <remarks>
///     <para>
///         The inputs are the meshes already in <c>tests/data</c>: Vixen's <c>TestShapes</c>
///         (<c>test-shapes/</c>) and every shape at its defaults (<c>shapes/{kind}.txt</c>, mesh
///         <c>shape</c>). Each gets two files. The manifest, <c>cleanup/{name}.txt</c>, one record per
///         line: <c>source PATH MESH</c>; per case <c>case NAME VERB key=value ...</c> (lists
///         comma-separated, possibly empty; floats as <c>"R"</c>), then <c>cut NAME FACE fx fy fz tx ty
///         tz</c> per knife cut and <c>add NAME x y z</c> per position added before a stitch, then what
///         the verb gave, <c>made NAME ...</c>: the faces of a knife or an append, the map of a compact,
///         nothing for a detach, and the count of the rest. The meshes, <c>cleanup/{name}-meshes.txt</c>,
///         in <c>OracleData</c>'s format without the triangles: one per case, named as the case, and a
///         detach's taken mesh as <c>NAME-taken</c>.
///     </para>
///     <para>
///         The sphere, capsule, torus and pipe go to the sweep, as <c>Operations</c>' do.
///     </para>
/// </remarks>
static class Cleanup {
    static readonly HashSet<ShapeKind> Large = [ShapeKind.Sphere, ShapeKind.Capsule, ShapeKind.Torus, ShapeKind.Pipe];

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        Write(files, "tube-8-3", Run(commit, "test-shapes/tube-8-3.txt", "tube-8-3", static () => Fixtures.Smoothed(TestShapes.Tube())));
        Write(files, "grid-3-3", Run(commit, "test-shapes/grid-3-3.txt", "grid-3-3", static () => Fixtures.Smoothed(TestShapes.Grid())));
        Write(files, "box-1", Run(commit, "test-shapes/box-1.txt", "box-1", static () => Fixtures.Smoothed(TestShapes.Box())));

        foreach (var kind in Enum.GetValues<ShapeKind>()) {
            var name = Name(kind);

            Write(Large.Contains(kind) ? sweep : files, name, Run(commit, $"shapes/{name}.txt", "shape", () => Fixtures.Smoothed(MeshShapes.Create(kind))));
        }
    }

    static void Write(SortedDictionary<string, string> into, string name, (string Manifest, string Meshes) written) {
        into[$"cleanup/{name}.txt"] = written.Manifest;
        into[$"cleanup/{name}-meshes.txt"] = written.Meshes;
    }

    static (string Manifest, string Meshes) Run(string commit, string source, string mesh, Func<EditMesh> make) {
        var manifest = new StringBuilder();
        var meshes = new StringBuilder();
        var header = Text.Header(commit);

        manifest.Append(header).Append("source ").Append(source).Append(' ').Append(mesh).Append("\nsmoothing ").Append(Int(Fixtures.SmoothingGroups)).Append('\n');
        meshes.Append(header);

        var shape = make();
        var faces = shape.FaceCount;
        var edges = shape.Edges.Count;
        var positions = shape.PositionCount;
        var low = shape.Positions[0];
        var high = shape.Positions[0];

        foreach (var position in shape.Positions) {
            low = Vector3.Min(low, position);
            high = Vector3.Max(high, position);
        }

        var diagonal = (high - low).Length();
        var first = shape.CornersOf(0).ToArray();
        // The plane has one face.
        var next = Math.Min(1, faces - 1);
        var second = shape.CornersOf(next).ToArray();

        Vector3 At(int position) => shape.Positions[position];

        // The midpoints of a face's first edge and of the edge opposite it.
        KnifeCut Across(int face) {
            var loop = shape.CornersOf(face).ToArray();
            var opposite = loop.Length / 2;

            return new(face, Vector3.Lerp(At(loop[0]), At(loop[1]), 0.5f), Vector3.Lerp(At(loop[opposite]), At(loop[(opposite + 1) % loop.Length]), 0.5f));
        }

        void Case(string name, string verb, string arguments, Func<EditMesh, IReadOnlyList<int>> run, KnifeCut[]? cuts = null, Vector3[]? added = null, bool empty = false) {
            var target = empty ? new EditMesh() : make();

            manifest.Append("case ").Append(name).Append(' ').Append(verb).Append(' ').Append(arguments).Append(empty ? " input=empty" : "").Append('\n');

            foreach (var cut in cuts ?? []) {
                manifest.Append("cut ").Append(name).Append(' ').Append(Int(cut.Face)).Append(' ').Append(Vector(cut.From, ' ')).Append(' ').Append(Vector(cut.To, ' ')).Append('\n');
            }

            foreach (var position in added ?? []) {
                manifest.Append("add ").Append(name).Append(' ').Append(Vector(position, ' ')).Append('\n');
                target.AddPosition(position);
            }

            var made = run(target);

            manifest.Append("made ").Append(name);

            foreach (var value in made) {
                manifest.Append(' ').Append(Int(value));
            }

            manifest.Append('\n');
            new OracleWriter(meshes).Mesh(name, target, triangles: false);
        }

        void Knife(string name, KnifeCut[] cuts) =>
            Case(name, "knife", "", target => MeshOperations.Knife(target, cuts), cuts: cuts);

        Knife("knife-one", [Across(0)]);
        Knife("knife-stroke", [Across(0), Across(next), new(0, Across(next).From, Across(next).To), Across(faces / 2), new(faces + 2, Across(0).From, Across(0).To)]);
        Knife("knife-corners", [new(0, At(first[0]), first.Length >= 4 ? At(first[2]) : Vector3.Lerp(At(first[1]), At(first[2]), 0.5f))]);
        Knife("knife-refused", [new(0, Vector3.Lerp(At(first[0]), At(first[1]), 0.25f), Vector3.Lerp(At(first[0]), At(first[1]), 0.75f)), new(next, At(second[0]), At(second[1])), new(2, At(first[0]), At(first[0]))]);
        // Vixen inserts the midpoint before it finds the chord separates nothing, so the position stays.
        Knife("knife-refused-insert", [new(0, Vector3.Lerp(At(first[0]), At(first[1]), 0.5f), At(first[1]))]);

        int[] edge = [first[0], first[1]];
        int[] around = [..first, positions + 3, first[0], -1];
        int[] far = [0, positions - 1];
        var point = new Vector3(0.25f, 0.5f, -0.75f);

        Case("weld-two", "weld", $"positions={List(edge)}", target => [MeshOperations.Weld(target, edge)]);
        Case("weld-at", "weld", $"positions={List(around)} at={Vector(point, ',')}", target => [MeshOperations.Weld(target, around, point)]);
        Case("weld-far", "weld", $"positions={List(far)}", target => [MeshOperations.Weld(target, far)]);

        var fine = diagonal * MeshOperations.DefaultMergeTolerance;
        var coarse = diagonal * 0.15f;

        Case("merge-fine", "merge", $"distance={Float(fine)}", target => [MeshOperations.MergeByDistance(target, fine)]);
        Case("merge-coarse", "merge", $"distance={Float(coarse)}", target => [MeshOperations.MergeByDistance(target, coarse)]);

        int[] one = [0];
        int[] several = [0, edges / 2, edges - 1, edges + 3, 0];

        Case("dissolve-one", "dissolve", $"edges={List(one)}", target => [MeshOperations.Dissolve(target, one)]);
        Case("dissolve-several", "dissolve", $"edges={List(several)}", target => [MeshOperations.Dissolve(target, several)]);

        int[] gone = [0, faces / 2, faces + 1, 0];

        Case("delete", "delete", $"faces={List(gone)}", target => [MeshOperations.Delete(target, gone)]);

        // On face 0's first edge, at its middle twice (a tie), and at a third and two thirds of its second.
        var middle = Vector3.Lerp(At(first[0]), At(first[1]), 0.5f);
        Vector3[] added = [middle, Vector3.Lerp(At(first[1]), At(first[2]), 2f / 3f), Vector3.Lerp(At(first[1]), At(first[2]), 1f / 3f), middle];

        Case("stitch-as-is", "stitch", "", target => [MeshOperations.Stitch(target)]);
        Case("stitch-added", "stitch", "", target => [MeshOperations.Stitch(target)], added: added);

        int[] third = [..Enumerable.Range(0, Math.Max(1, faces / 3))];

        Case("compact-as-is", "compact", "delete=", target => MeshOperations.Compact(target));
        Case("compact-holed", "compact", $"delete={List(third)}", target => {
            MeshOperations.Delete(target, third);
            return MeshOperations.Compact(target);
        });

        int[] taken = [0, 2, faces + 4];
        int[] copied = [next];

        Case("detach-move", "detach", $"faces={List(taken)} keep=false", target => {
            new OracleWriter(meshes).Mesh("detach-move-taken", MeshOperations.Detach(target, taken)!, triangles: false);
            return [];
        });
        Case("detach-copy", "detach", $"faces={List(copied)} keep=true", target => {
            new OracleWriter(meshes).Mesh("detach-copy-taken", MeshOperations.Detach(target, copied, true)!, triangles: false);
            return [];
        });

        var offset = new Vector3(4f, 0f, 0f);
        var placed = new Vector3(0f, -1f, 2.5f);

        Case("append-self", "append", $"offset={Vector(offset, ',')}", target => MeshOperations.Append(target, make(), Matrix4x4.FromTranslation(offset)));
        Case("append-empty", "append", $"offset={Vector(placed, ',')}", target => MeshOperations.Append(target, make(), Matrix4x4.FromTranslation(placed)), empty: true);

        return (manifest.ToString(), meshes.ToString());
    }

    static string List(int[] values) => string.Join(',', values.Select(static value => Int(value)));
}
