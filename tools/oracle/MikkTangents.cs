// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Tests;

namespace Geometry.Oracle;

/// <summary>
///     What Vixen's <see cref="MikkTSpace" /> makes of the Mikk soups (#21), bit for bit, beside the
///     values <c>mikktspace.c</c> printed (<c>mikk/known-values.txt</c>), which are rounded to six digits.
/// </summary>
/// <remarks>
///     <para>
///         <c>mikk-tangents/tangents.txt</c> has the known values' layout: <c>NAME COUNT</c>, then
///         <c>x y z w</c> per corner, each float as <c>float.ToString("R")</c>; a line starting with
///         <c>#</c> is a comment. It holds the seven <see cref="MikkFixtures" /> soups, and three more
///         whose soups are written beside it as <c>mikk-tangents/{name}.txt</c> in <c>OracleData</c>'s
///         format: the plane with a triangle of no area welded to it, a triangle of three identical
///         points (the weld's zero-width grid), and a fan of 256 triangles round one vertex on a cone.
///     </para>
/// </remarks>
static class MikkTangents {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        var tangents = new StringBuilder();

        tangents.Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        foreach (var soup in MikkFixtures.All) {
            Tangents(tangents, soup.Name, MikkTSpace.Generate(soup.Positions, soup.Normals, soup.TexCoords));
        }

        foreach (var soup in (MikkFixtures.Soup[])[PlaneWithDegenerate(), Identical(), Pole(256)]) {
            var writer = new OracleWriter(commit);

            writer.Soup(soup.Name, soup.Positions, [..Enumerable.Range(0, soup.Positions.Length)], soup.Normals, soup.TexCoords);
            files[$"mikk-tangents/{soup.Name}.txt"] = writer.ToString();
            Tangents(tangents, soup.Name, MikkTSpace.Generate(soup.Positions, soup.Normals, soup.TexCoords));
        }

        files["mikk-tangents/tangents.txt"] = tangents.ToString();
    }

    static void Tangents(StringBuilder text, string name, Vector4[] values) {
        text.Append(name).Append(' ').Append(values.Length.ToString(CultureInfo.InvariantCulture)).Append('\n');

        foreach (var value in values) {
            text.Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append(' ').Append(Float(value.Z)).Append(' ').Append(Float(value.W)).Append('\n');
        }
    }

    /// <summary>The plane, and a triangle of no area on two of its corners (<c>MikkTSpaceTests.cs:166</c>).</summary>
    static MikkFixtures.Soup PlaneWithDegenerate() {
        var plane = MikkFixtures.Plane();

        return new(
            "plane-degenerate",
            [..plane.Positions, plane.Positions[0], plane.Positions[0], plane.Positions[2]],
            [..plane.Normals, plane.Normals[0], plane.Normals[0], plane.Normals[2]],
            [..plane.TexCoords, plane.TexCoords[0], plane.TexCoords[0], plane.TexCoords[2]]
        );
    }

    /// <summary>One triangle of three identical points: the weld's axis has no width.</summary>
    static MikkFixtures.Soup Identical() {
        var point = new Vector3(0.5f, 0.5f, 0.5f);

        return new("identical", [point, point, point], [Vector3.UnitZ, Vector3.UnitZ, Vector3.UnitZ], [new(0f, 0f), new(1f, 0f), new(0f, 1f)]);
    }

    /// <summary>
    ///     A fan of <paramref name="sides" /> triangles round an apex at (0, 0, 0.5), the rim a unit circle
    ///     at z = 0, smooth normals, and the disc's planar projection as its texture coordinates.
    /// </summary>
    static MikkFixtures.Soup Pole(int sides) {
        List<Vector3> points = [];
        List<Vector3> normals = [];
        List<Vector2> uvs = [];

        void Corner(Vector3 point, Vector3 normal) {
            points.Add(point);
            normals.Add(normal);
            uvs.Add(new(0.5f + 0.5f * point.X, 0.5f - 0.5f * point.Y));
        }

        Vector3 Rim(int at) {
            var angle = MathF.Tau * at / sides;

            return new(MathF.Cos(angle), MathF.Sin(angle), 0f);
        }

        var apex = new Vector3(0f, 0f, 0.5f);

        for (var at = 0; at < sides; at++) {
            var (one, two) = (Rim(at), Rim((at + 1) % sides));

            Corner(apex, Vector3.UnitZ);
            Corner(one, Vector3.Normalize(new(one.X * 0.5f, one.Y * 0.5f, 1f)));
            Corner(two, Vector3.Normalize(new(two.X * 0.5f, two.Y * 0.5f, 1f)));
        }

        return new($"pole-{sides}", [..points], [..normals], [..uvs]);
    }

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);
}
