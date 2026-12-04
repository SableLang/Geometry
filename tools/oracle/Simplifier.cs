// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Rendering.VirtualGeometry;

namespace Geometry.Oracle;

/// <summary>
///     The simplifier's oracle (#22): Vixen's <c>MeshSimplifier.Simplify</c> on fixed inputs, with
///     <c>Topology</c>'s weld, seams and boundary, written to <c>simplifier/{name}.txt</c>. The test
///     soups are <c>Shapes.cs</c> of Vixen's VirtualGeometry tests, compiled from the checkout as
///     <c>Topology.cs</c> is.
/// </summary>
/// <remarks>
///     A file of its own format, one record per line: <c>position x y z</c> and <c>texcoord u v</c> per
///     vertex; <c>welded ...</c> (what <c>Topology.Weld</c> gave); <c>seam ...</c> (the welded vertices
///     <c>FindSeams</c> flagged); <c>vertex-error v e</c> (each non-zero error carried in);
///     <c>corners ...</c> (the input triangles); <c>locked a b</c> (each locked edge's welded ends, by
///     ascending key); <c>target n</c>; then what <c>Simplify</c> gave: <c>result-corners ...</c>,
///     <c>result-error e</c>, and <c>update v e</c> per update in order. Floats as
///     <c>float.ToString("R")</c>.
/// </remarks>
static class Simplifier {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        var sphere = Shapes.Sphere(3);
        var grid = Shapes.Grid(12);
        var strip = Strip();
        var cylinder = Cylinder(16, 8);

        files["simplifier/sphere.txt"] = Case(commit, sphere, Locked.None, sphere.TriangleCount / 4);
        files["simplifier/sphere-eighth.txt"] = Case(commit, sphere, Locked.None, sphere.TriangleCount / 8);
        files["simplifier/grid-locked.txt"] = Case(commit, grid, Locked.Boundary, grid.TriangleCount / 8);
        files["simplifier/grid-free.txt"] = Case(commit, grid, Locked.None, grid.TriangleCount / 8);
        files["simplifier/strip.txt"] = Case(commit, strip, Locked.None, 4);
        files["simplifier/cylinder.txt"] = Case(commit, cylinder, Locked.None, cylinder.TriangleCount / 4);
        files["simplifier/cylinder-locked.txt"] = Case(commit, cylinder, Locked.Boundary, cylinder.TriangleCount / 4);
        files["simplifier/sphere-twice.txt"] = Twice(commit, sphere);
    }

    enum Locked { None, Boundary }

    static string Case(string commit, MeshletBuildInput mesh, Locked locking, int target) {
        var welded = Topology.Weld(mesh.Positions);
        var locked = locking == Locked.Boundary
            ? Topology.BoundaryEdges(mesh.Indices, welded, Enumerable.Range(0, mesh.TriangleCount).ToArray())
            : [];

        return Write(commit, mesh, welded, new float[mesh.VertexCount], mesh.Indices, locked, target);
    }

    /// <summary>
    ///     A sphere simplified to a half and that result to a half again, the first pass's updates folded
    ///     into the error the second carries in, as <c>MeshletBuilder</c> folds them. The file is the second
    ///     call.
    /// </summary>
    static string Twice(string commit, MeshletBuildInput mesh) {
        var welded = Topology.Weld(mesh.Positions);
        var seam = Topology.FindSeams(mesh, welded);
        var error = new float[mesh.VertexCount];
        var first = Vixen.Geometry.MeshSimplifier.Simplify(mesh.Positions, welded, seam, error, mesh.Indices, [], mesh.TriangleCount / 2);

        foreach (var (vertex, value) in first.Updates) {
            error[vertex] = value;
        }

        return Write(commit, mesh, welded, error, first.Corners, [], first.Corners.Length / 6);
    }

    static string Write(string commit, MeshletBuildInput mesh, int[] welded, float[] vertexError, int[] corners, HashSet<long> locked, int target) {
        var seam = Topology.FindSeams(mesh, welded);
        var result = Vixen.Geometry.MeshSimplifier.Simplify(mesh.Positions, welded, seam, vertexError, corners, locked, target);
        var text = new StringBuilder();

        text.Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        foreach (var position in mesh.Positions) {
            text.Append("position ").Append(Float(position.X)).Append(' ').Append(Float(position.Y)).Append(' ').Append(Float(position.Z)).Append('\n');
        }

        foreach (var texCoord in mesh.TexCoords) {
            text.Append("texcoord ").Append(Float(texCoord.X)).Append(' ').Append(Float(texCoord.Y)).Append('\n');
        }

        Line(text, "welded", welded);
        Line(text, "seam", Enumerable.Range(0, seam.Length).Where(vertex => seam[vertex]).ToArray());

        for (var vertex = 0; vertex < vertexError.Length; vertex++) {
            if (vertexError[vertex] != 0) {
                text.Append("vertex-error ").Append(Int(vertex)).Append(' ').Append(Float(vertexError[vertex])).Append('\n');
            }
        }

        Line(text, "corners", corners);

        foreach (var key in locked.Order()) {
            text.Append("locked ").Append(Int((int)(key >> 32))).Append(' ').Append(Int((int)(key & 0xFFFFFFFF))).Append('\n');
        }

        text.Append("target ").Append(Int(target)).Append('\n');
        Line(text, "result-corners", result.Corners);
        text.Append("result-error ").Append(Float(result.Error)).Append('\n');

        foreach (var (vertex, value) in result.Updates) {
            text.Append("update ").Append(Int(vertex)).Append(' ').Append(Float(value)).Append('\n');
        }

        return text.ToString();
    }

    /// <summary>The strip of <c>MeshSimplifierTests.ASeamIsNeverCollapsedInto</c>, line for line.</summary>
    static MeshletBuildInput Strip() {
        var positions = new List<Vector3>();
        var texcoords = new List<Vector2>();
        var indices = new List<int>();

        for (var x = 0; x <= 8; x++) {
            positions.Add(new(x / 8f, 0, 0));
            texcoords.Add(new(x / 8f, 0));
            positions.Add(new(x / 8f, 0, 0.5f));
            texcoords.Add(new(x / 8f, 1));
            positions.Add(new(x / 8f, 0, 0.5f));
            texcoords.Add(new(x / 8f, 0));
            positions.Add(new(x / 8f, 0, 1f));
            texcoords.Add(new(x / 8f, 1));
        }

        for (var x = 0; x < 8; x++) {
            indices.AddRange([x * 4, x * 4 + 1, x * 4 + 4, x * 4 + 4, x * 4 + 1, x * 4 + 5]);
            indices.AddRange([x * 4 + 2, x * 4 + 3, x * 4 + 6, x * 4 + 6, x * 4 + 3, x * 4 + 7]);
        }

        return new() { Positions = [..positions], TexCoords = [..texcoords], Indices = [..indices] };
    }

    /// <summary>
    ///     An open cylinder of unit radius round y, <paramref name="sides" /> quads round and
    ///     <paramref name="rings" /> along, with a UV seam: each ring has <c>sides + 1</c> vertices, the
    ///     last a copy of the first's position (the same floats) at u = 1 rather than 0. New for #22; the
    ///     positions are written to the file, so the Sable test reads them rather than rebuilding them.
    /// </summary>
    static MeshletBuildInput Cylinder(int sides, int rings) {
        var positions = new List<Vector3>();
        var texcoords = new List<Vector2>();
        var indices = new List<int>();

        for (var ring = 0; ring <= rings; ring++) {
            for (var side = 0; side <= sides; side++) {
                var angle = side % sides * (2 * MathF.PI / sides);

                positions.Add(new(MathF.Cos(angle), (float)ring / rings, MathF.Sin(angle)));
                texcoords.Add(new((float)side / sides, (float)ring / rings));
            }
        }

        for (var ring = 0; ring < rings; ring++) {
            for (var side = 0; side < sides; side++) {
                var a = ring * (sides + 1) + side;
                var b = a + sides + 1;

                indices.AddRange([a, b, a + 1, a + 1, b, b + 1]);
            }
        }

        return new() { Positions = [..positions], TexCoords = [..texcoords], Indices = [..indices] };
    }

    static void Line(StringBuilder text, string keyword, ReadOnlySpan<int> values) {
        text.Append(keyword);

        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }

        text.Append('\n');
    }

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
