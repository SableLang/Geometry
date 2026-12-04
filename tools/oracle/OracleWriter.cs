// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;

namespace Geometry.Oracle;

/// <summary>
///     Writes the oracle's text format, which `Geometry.Testing`'s `OracleData` reads: UTF-8, one record
///     per line, `\n` at the end of each, a keyword and then its values separated by single spaces.
/// </summary>
/// <remarks>
///     <para>
///         <c>soup NAME</c> starts a triangle soup, <c>mesh NAME</c> an <see cref="EditMesh" />; the
///         records after either belong to it. <c>position x y z</c>, <c>normal x y z</c> and
///         <c>texcoord u v</c> are one per position or corner; <c>triangle a b c</c> is the soup's
///         triangles, or the mesh's <c>Triangulate()</c>; <c>remap ...</c> is the soup's weld remap;
///         <c>groups coplanarity|assigned</c>, <c>face group smoothing c0 c1 ...</c>, and the
///         <c>Validate()</c> report's <c>non-manifold</c>, <c>boundary</c>, <c>reversed</c>,
///         <c>degenerate</c> (each its whole list on one line) and <c>orphans n</c> are the mesh's.
///         A line starting with <c>#</c> is a comment.
///     </para>
///     <para>
///         Floats are <c>float.ToString("R", InvariantCulture)</c>: the shortest text that reads back
///         as the same bits.
///     </para>
/// </remarks>
sealed class OracleWriter {
    readonly StringBuilder text = new();

    public OracleWriter(string commit) => text.Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

    public override string ToString() => text.ToString();

    public void Soup(string name, ReadOnlySpan<Vector3> positions, ReadOnlySpan<int> indices, ReadOnlySpan<Vector3> normals = default, ReadOnlySpan<Vector2> texCoords = default, ReadOnlySpan<int> remap = default) {
        text.Append("soup ").Append(name).Append('\n');
        Positions(positions);
        Normals(normals);
        TexCoords(texCoords);
        Triangles(indices);

        if (!remap.IsEmpty) {
            Line("remap", remap);
        }
    }

    public void Mesh(string name, EditMesh mesh) {
        text.Append("mesh ").Append(name).Append('\n');
        text.Append("groups ").Append(mesh.GroupSource == MeshGroupSource.Assigned ? "assigned" : "coplanarity").Append('\n');
        Positions(mesh.Positions);

        for (var at = 0; at < mesh.FaceCount; at++) {
            var face = mesh.Faces[at];

            text.Append("face ").Append(Int(face.Group)).Append(' ').Append(Int(face.Smoothing));

            foreach (var corner in mesh.CornersOf(at)) {
                text.Append(' ').Append(Int(corner));
            }

            text.Append('\n');
        }

        Normals(mesh.Normals);
        TexCoords(mesh.TexCoords);
        Triangles(mesh.Triangulate());

        var report = mesh.Validate();

        Line("non-manifold", report.NonManifold.ToArray());
        Line("boundary", report.Boundary.ToArray());
        Line("reversed", report.Reversed.ToArray());
        Line("degenerate", report.Degenerate.ToArray());
        text.Append("orphans ").Append(Int(report.Orphans)).Append('\n');
    }

    void Positions(ReadOnlySpan<Vector3> values) {
        foreach (var value in values) {
            text.Append("position ").Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append(' ').Append(Float(value.Z)).Append('\n');
        }
    }

    void Normals(ReadOnlySpan<Vector3> values) {
        foreach (var value in values) {
            text.Append("normal ").Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append(' ').Append(Float(value.Z)).Append('\n');
        }
    }

    void TexCoords(ReadOnlySpan<Vector2> values) {
        foreach (var value in values) {
            text.Append("texcoord ").Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append('\n');
        }
    }

    void Triangles(ReadOnlySpan<int> indices) {
        for (var index = 0; index + 2 < indices.Length; index += 3) {
            text.Append("triangle ").Append(Int(indices[index])).Append(' ').Append(Int(indices[index + 1])).Append(' ').Append(Int(indices[index + 2])).Append('\n');
        }
    }

    void Line(string keyword, ReadOnlySpan<int> values) {
        text.Append(keyword);

        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }

        text.Append('\n');
    }

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
