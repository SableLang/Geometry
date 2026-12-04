// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Geometry;
using Vixen.Geometry.Tests;

namespace Geometry.Oracle;

/// <summary>
///     Every walk of <c>MeshTopology</c> (#15) from every seed of the oracle's meshes: <c>EdgeLoop</c>,
///     <c>EdgeRing</c> and <c>BoundaryLoop</c> from every edge, <c>Coplanar</c> and <c>Shell</c> from
///     every face, and <c>Group</c> of every group that is used, plus one past the last.
/// </summary>
/// <remarks>
///     The meshes are the ones already in <c>tests/data</c>, read back by the Sable test from there:
///     every shape at its defaults, as built (<c>shapes/{kind}.txt</c>, mesh <c>shape</c>) and as welded
///     from its triangles (mesh <c>welded</c>); Vixen's <c>TestShapes</c> (<c>test-shapes/</c>); and the
///     welded Awkward soup of seed 7 (<c>welds/mikk-awkward-7.txt</c>), for its fins and doubled
///     triangles. One file each, <c>topology/{name}.txt</c>, one record per line:
///     <c>source PATH MESH</c>, <c>counts EDGES FACES</c>, then <c>loop SEED ...</c>,
///     <c>ring SEED ...</c>, <c>boundary SEED true|false ...</c>, <c>coplanar SEED ...</c>,
///     <c>shell SEED COUNT FNV</c> and <c>group GROUP ...</c>, each with the walk's whole answer in
///     order — except a shell, which is the whole mesh from every face of a connected one, n² values in
///     all, and is recorded as its length and the FNV-1a hash of its values in order (<c>Fnv</c>).
/// </remarks>
static class TopologyWalks {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        foreach (var kind in Enum.GetValues<ShapeKind>()) {
            var name = string.Concat(kind.ToString().Select(static (c, at) => at > 0 && char.IsUpper(c) ? "-" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
            var shape = MeshShapes.Create(kind);

            files[$"topology/{name}.txt"] = Walks(commit, $"shapes/{name}.txt", "shape", shape);
            files[$"topology/{name}-welded.txt"] = Walks(commit, $"shapes/{name}.txt", "welded", EditMesh.FromTriangles(shape.Positions, shape.Triangulate()));
        }

        files["topology/tube-8-3.txt"] = Walks(commit, "test-shapes/tube-8-3.txt", "tube-8-3", TestShapes.Tube());
        files["topology/grid-3-3.txt"] = Walks(commit, "test-shapes/grid-3-3.txt", "grid-3-3", TestShapes.Grid());
        files["topology/box-1.txt"] = Walks(commit, "test-shapes/box-1.txt", "box-1", TestShapes.Box());

        var awkward = MikkFixtures.All.Single(static soup => soup.Name == "awkward-7");

        files["topology/mikk-awkward-7.txt"] = Walks(commit, "welds/mikk-awkward-7.txt", "welded", EditMesh.FromTriangles(awkward.Positions, [..Enumerable.Range(0, awkward.Positions.Length)]));
    }

    static string Walks(string commit, string source, string mesh, EditMesh walked) {
        var text = new StringBuilder();
        List<int> into = [];

        text.Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");
        text.Append("source ").Append(source).Append(' ').Append(mesh).Append('\n');
        text.Append("counts ").Append(Int(walked.Edges.Count)).Append(' ').Append(Int(walked.FaceCount)).Append('\n');

        for (var edge = 0; edge < walked.Edges.Count; edge++) {
            MeshTopology.EdgeLoop(walked, edge, into);
            Line(text, "loop", edge, into);
        }

        for (var edge = 0; edge < walked.Edges.Count; edge++) {
            MeshTopology.EdgeRing(walked, edge, into);
            Line(text, "ring", edge, into);
        }

        for (var edge = 0; edge < walked.Edges.Count; edge++) {
            var closed = MeshTopology.BoundaryLoop(walked, edge, into);

            text.Append("boundary ").Append(Int(edge)).Append(closed ? " true" : " false");
            Values(text, into);
        }

        for (var face = 0; face < walked.FaceCount; face++) {
            MeshTopology.Coplanar(walked, face, into);
            Line(text, "coplanar", face, into);
        }

        for (var face = 0; face < walked.FaceCount; face++) {
            MeshTopology.Shell(walked, face, into);
            text.Append("shell ").Append(Int(face)).Append(' ').Append(Int(into.Count)).Append(' ').Append(Fnv(into)).Append('\n');
        }

        var groups = new SortedSet<int>();

        for (var face = 0; face < walked.FaceCount; face++) {
            groups.Add(walked.Faces[face].Group);
        }

        groups.Add(groups.Count == 0 ? 0 : groups.Max + 1);

        foreach (var group in groups) {
            MeshTopology.Group(walked, group, into);
            Line(text, "group", group, into);
        }

        return text.ToString();
    }

    static void Line(StringBuilder text, string keyword, int seed, List<int> values) {
        text.Append(keyword).Append(' ').Append(Int(seed));
        Values(text, values);
    }

    static void Values(StringBuilder text, List<int> values) {
        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }

        text.Append('\n');
    }

    /// <summary>
    ///     FNV-1a, 64 bits, over the values in order, each as its 32-bit pattern widened unsigned: a
    ///     shell from every face of a mesh of n faces is n² values, so it is recorded as its count and
    ///     this rather than written out.
    /// </summary>
    static string Fnv(List<int> values) {
        var hash = 14695981039346656037UL;

        foreach (var value in values) {
            hash = unchecked((hash ^ (uint)value) * 1099511628211UL);
        }

        return hash.ToString("x16", CultureInfo.InvariantCulture);
    }

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
