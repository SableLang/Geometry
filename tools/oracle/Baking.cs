// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;
using static Geometry.Oracle.Text;

namespace Geometry.Oracle;

/// <summary>
///     The bake's texel layout (#29): what Vixen's internal <c>BakeCharts.Build</c> — reached by reflection,
///     so it is Vixen's own compiled code — claims on the targets of #53's benchmark meshes, at 256² and
///     1024², and on the hard box at 256 × 128 too, a non-square atlas.
/// </summary>
/// <remarks>
///     <para>
///         Each target is written once, <c>baking/{name}.txt</c>, as an <c>OracleData</c> mesh named
///         <c>target</c>. Each atlas is written to <c>baking/{name}-{width}x{rows}.txt</c> in this file's own
///         format: <c>atlas WIDTH ROWS TRIANGLES</c>; then for every row <c>owners Y</c> and <c>others Y</c>,
///         each followed by the row's values run-length encoded as <c>VALUE COUNT</c> pairs (an unclaimed
///         owner is <c>int.MaxValue</c>, an absent other <c>-1</c>, as Vixen holds them); then <c>rows</c>
///         and a 0 or 1 per row, Vixen's <c>rowHasContent</c>.
///     </para>
///     <para>
///         The targets are #53's: <c>Unwrapped(Icosphere(3, 1), 0)</c> (<c>sphere</c>), <c>HardBox()</c>
///         (<c>hard-box</c>) and <c>Band(256, 128)</c> (<c>band</c>), their generators copied from Vixen's
///         tests (<c>MeshMapTests.cs:740</c>, <c>:860</c>; <c>HardEdgeBakeTests.cs:21</c>;
///         <c>TangentBakeTests.cs:19</c>), which are in an xUnit project the exporter does not build. The
///         band (16 MB as a mesh) and every 1024² atlas go to the uncommitted sweep.
///     </para>
/// </remarks>
static class Baking {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        (string Name, EditMesh Mesh, bool Large)[] targets = [
            ("sphere", Unwrapped(Icosphere(3, 1f)), false),
            ("hard-box", HardBox(), false),
            ("band", Band(256, 128), true)
        ];

        foreach (var (name, mesh, large) in targets) {
            var writer = new OracleWriter(commit);

            writer.Mesh("target", mesh);
            (large ? sweep : files)[$"baking/{name}.txt"] = writer.ToString();

            foreach (var (width, rows) in (ReadOnlySpan<(int, int)>)[(256, 256), (1024, 1024)]) {
                (large || width > 256 ? sweep : files)[$"baking/{name}-{width}x{rows}.txt"] = Claims(commit, mesh, width, rows);
            }
        }

        files["baking/hard-box-256x128.txt"] = Claims(commit, HardBox(), 256, 128);
    }

    /// <summary>Vixen's owners, others and row flags for a target at an atlas size.</summary>
    static string Claims(string commit, EditMesh target, int width, int rows) {
        var charts = typeof(MapBaker).Assembly.GetType("Vixen.Geometry.Remeshing.BakeCharts", throwOnError: true)!;
        var build = charts.GetMethod("Build", BindingFlags.Public | BindingFlags.Static)!;
        var settings = new BakeSettings { Resolution = width, Height = rows == width ? null : rows };
        var built = build.Invoke(null, [target, settings, new ParallelOptions(), CancellationToken.None])!;
        var owners = (int[])Field(charts, "owners").GetValue(built)!;
        var others = (int[])Field(charts, "others").GetValue(built)!;
        var flags = (bool[])Field(charts, "rowHasContent").GetValue(built)!;
        var triangles = (Array)Field(charts, "triangles").GetValue(built)!;
        var text = new StringBuilder();

        text.Append(Text.Header(commit));
        text.Append("atlas ").Append(Int(width)).Append(' ').Append(Int(rows)).Append(' ').Append(Int(triangles.Length)).Append('\n');

        for (var row = 0; row < rows; row++) {
            Runs(text, "owners", row, owners.AsSpan(row * width, width));
            Runs(text, "others", row, others.AsSpan(row * width, width));
        }

        text.Append("rows");

        foreach (var flag in flags) {
            text.Append(flag ? " 1" : " 0");
        }

        text.Append('\n');

        return text.ToString();
    }

    static FieldInfo Field(Type type, string name) => type.GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!;

    static void Runs(StringBuilder text, string keyword, int row, ReadOnlySpan<int> values) {
        text.Append(keyword).Append(' ').Append(Int(row));

        for (var at = 0; at < values.Length;) {
            var end = at + 1;

            while (end < values.Length && values[end] == values[at]) {
                end++;
            }

            text.Append(' ').Append(Int(values[at])).Append(' ').Append(Int(end - at));
            at = end;
        }

        text.Append('\n');
    }

    // ---- Vixen's test fixtures, copied (see the remarks) ----

    /// <summary><c>HardEdgeBakeTests.HardBox</c>.</summary>
    internal static EditMesh HardBox(float half = 1f) {
        var mesh = new EditMesh();
        var corners = new int[8];

        for (var at = 0; at < 8; at++) {
            corners[at] = mesh.AddPosition(
                new((at & 1) == 0 ? -half : half, (at & 2) == 0 ? -half : half, (at & 4) == 0 ? -half : half)
            );
        }

        int[][] faces = [[0, 4, 6, 2], [1, 3, 7, 5], [0, 1, 5, 4], [2, 6, 7, 3], [0, 2, 3, 1], [4, 5, 7, 6]];
        List<Vector2> uvs = [];
        List<Vector3> normals = [];

        for (var face = 0; face < 6; face++) {
            Span<int> loop =
                [corners[faces[face][0]], corners[faces[face][1]], corners[faces[face][2]], corners[faces[face][3]]];

            mesh.AddFace(loop);

            var normal = mesh.Normal(face);
            normal = Vector3.Normalize(normal);

            var (u, v) = (face % 3, face / 3);

            for (var at = 0; at < 4; at++) {
                normals.Add(normal);
            }

            uvs.Add(Chart(u, v, 0f, 0f));
            uvs.Add(Chart(u, v, 1f, 0f));
            uvs.Add(Chart(u, v, 1f, 1f));
            uvs.Add(Chart(u, v, 0f, 1f));
        }

        mesh.SetNormals([..normals]);
        mesh.SetTexCoords([..uvs]);

        return mesh;
    }

    static Vector2 Chart(int u, int v, float x, float y) =>
        new((u + 0.05f + x * 0.9f) / 3f, (v + 0.05f + y * 0.9f) / 2f);

    /// <summary><c>MeshMapTests.Unwrapped</c> with no lift, not apart.</summary>
    internal static EditMesh Unwrapped(EditMesh mesh) {
        var bounds = mesh.Bounds;
        var size = bounds.Maximum - bounds.Minimum;
        var tall = size.Y > 0f ? size.Y : 1f;
        var coordinates = new Vector2[mesh.CornerCount];

        for (var face = 0; face < mesh.FaceCount; face++) {
            var entry = mesh.Faces[face];
            var loop = mesh.CornersOf(face);

            for (var index = 0; index < loop.Length; index++) {
                var point = mesh.Positions[loop[index]];
                var v = 0.02f + (point.Y - bounds.Minimum.Y) / tall * 0.96f;
                var whole = (point.X - bounds.Minimum.X) / (size.X > 0f ? size.X : 1f);

                coordinates[entry.Start + index] = new(0.05f + whole * 0.9f, 0.05f + v * 0.9f);
            }
        }

        mesh.SetTexCoords(coordinates);

        return mesh;
    }

    /// <summary><c>MeshMapTests.Icosphere</c>.</summary>
    internal static EditMesh Icosphere(int subdivisions, float radius) {
        var t = (1f + MathF.Sqrt(5f)) / 2f;

        var points = new List<Vector3> {
            new(-1f, t, 0f), new(1f, t, 0f), new(-1f, -t, 0f), new(1f, -t, 0f),
            new(0f, -1f, t), new(0f, 1f, t), new(0f, -1f, -t), new(0f, 1f, -t),
            new(t, 0f, -1f), new(t, 0f, 1f), new(-t, 0f, -1f), new(-t, 0f, 1f)
        };

        var faces = new List<(int A, int B, int C)> {
            (0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11),
            (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
            (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
            (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)
        };

        for (var round = 0; round < subdivisions; round++) {
            var middles = new Dictionary<(int Low, int High), int>();
            var split = new List<(int A, int B, int C)>();

            foreach (var (a, b, c) in faces) {
                var ab = Middle(points, middles, a, b);
                var bc = Middle(points, middles, b, c);
                var ca = Middle(points, middles, c, a);

                split.Add((a, ab, ca));
                split.Add((b, bc, ab));
                split.Add((c, ca, bc));
                split.Add((ab, bc, ca));
            }

            faces = split;
        }

        var mesh = new EditMesh();

        foreach (var point in points) {
            mesh.AddPosition(Vector3.Normalize(point) * radius);
        }

        foreach (var (a, b, c) in faces) {
            Span<int> loop = [a, b, c];

            mesh.AddFace(loop);
        }

        return mesh;
    }

    static int Middle(List<Vector3> points, Dictionary<(int Low, int High), int> middles, int a, int b) {
        var key = a < b ? (a, b) : (b, a);

        if (middles.TryGetValue(key, out var at)) {
            return at;
        }

        points.Add((points[a] + points[b]) * 0.5f);
        middles[key] = points.Count - 1;

        return points.Count - 1;
    }

    /// <summary>
    ///     A mesh with the first faces of another after its own, moved, and turned inside out if asked:
    ///     <c>BakeFixtures.added</c>.
    /// </summary>
    internal static EditMesh Added(EditMesh mesh, EditMesh other, Vector3 by, int faces, bool flipped = false) {
        var added = new Dictionary<int, int>();

        // Only the positions its faces are of, or the ones left over would be in the mesh's bounds.
        int Position(int corner) =>
            added.TryGetValue(corner, out var at) ? at : added[corner] = mesh.AddPosition(other.Positions[corner] + by);

        for (var face = 0; face < faces; face++) {
            int[] loop = [..other.CornersOf(face).ToArray().Select(Position)];

            if (flipped) {
                Array.Reverse(loop);
            }

            mesh.AddFace(loop);
        }

        return mesh;
    }

    /// <summary><c>TangentBakeTests.Band</c>, not mirrored.</summary>
    internal static EditMesh Band(int sides, int rows) {
        var mesh = new EditMesh();
        List<Vector3> normals = [];
        List<Vector2> uvs = [];

        Vector3 On(int side, int row) {
            var around = MathF.Tau * side / sides;
            var up = 1.1f * ((float)row / rows - 0.5f);

            return new(MathF.Cos(around) * MathF.Cos(up), MathF.Sin(up), MathF.Sin(around) * MathF.Cos(up));
        }

        Vector2 Uv(int side, int row) {
            var along = (float)side / sides;

            return new(0.05f + 0.9f * along, 0.1f + 0.8f * row / rows);
        }

        void Triangle((int Side, int Row) a, (int Side, int Row) b, (int Side, int Row) c) {
            Span<int> loop = [
                mesh.AddPosition(On(a.Side, a.Row)),
                mesh.AddPosition(On(b.Side, b.Row)),
                mesh.AddPosition(On(c.Side, c.Row))
            ];

            mesh.AddFace(loop);
            normals.AddRange([On(a.Side, a.Row), On(b.Side, b.Row), On(c.Side, c.Row)]);
            uvs.AddRange([Uv(a.Side, a.Row), Uv(b.Side, b.Row), Uv(c.Side, c.Row)]);
        }

        for (var side = 0; side < sides; side++) {
            for (var row = 0; row < rows; row++) {
                Triangle((side, row), (side, row + 1), (side + 1, row));
                Triangle((side + 1, row), (side, row + 1), (side + 1, row + 1));
            }
        }

        mesh.SetNormals([..normals]);
        mesh.SetTexCoords([..uvs]);

        return mesh;
    }
}
