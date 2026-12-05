// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Rendering.VirtualGeometry;

namespace Geometry.Oracle;

/// <summary>
///     The cluster DAG's oracle (#56): Vixen's <c>MeshletBuilder.Build</c> on the meshes of its tests,
///     written to <c>cluster-dag/{name}.txt</c>, so the Sable build can be held to it bit for bit.
/// </summary>
/// <remarks>
///     A file of its own format, one record per line: <c>settings maxTriangles maxVertices groupSize
///     simplifyRatio fallbackTriangles maxLevels</c>; the input as <c>position x y z</c> and
///     <c>texcoord u v</c> per vertex and <c>indices ...</c>; then the DAG: <c>meshlet</c> per cluster
///     (vertex offset and count, triangle offset and count, bounds minimum and maximum, cone axis and
///     cosine, error, parent error, level, group, source, material, first bone, bone count),
///     <c>group level error children... | parents...</c> per group, <c>vertices ...</c>,
///     <c>triangles ...</c> (the corner bytes), <c>roots ...</c>, <c>levels n</c> and
///     <c>fallback ...</c>. Floats as <c>float.ToString("R")</c>, infinities spelled
///     <c>Infinity</c>. The build runs sequentially; Vixen's own test holds the parallel build to it.
/// </remarks>
static class ClusterDag {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        files["cluster-dag/sphere-3.txt"] = Case(commit, Shapes.Sphere(3), new() { Parallel = false });
        files["cluster-dag/sphere-4.txt"] = Case(commit, Shapes.Sphere(4), new() { Parallel = false });
        files["cluster-dag/grid-24.txt"] = Case(commit, Shapes.Grid(24), new() { Parallel = false });
        files["cluster-dag/strip.txt"] = Case(commit, Strip(), new() { MaxTriangles = 4, GroupSize = 2, Parallel = false });
        files["cluster-dag/cylinder.txt"] = Case(commit, Cylinder(16, 8), new() { MaxTriangles = 16, GroupSize = 4, FallbackTriangles = 100, Parallel = false });
    }

    /// <summary>
    ///     The seamed 16 × 8 cylinder of <c>Simplifier.cs</c>, line for line: its first and last columns share
    ///     positions and differ in the texture coordinate's u, so a UV seam runs up one side.
    /// </summary>
    internal static MeshletBuildInput Cylinder(int sides, int rings) {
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

    static string Case(string commit, MeshletBuildInput mesh, MeshletBuildSettings settings) {
        var built = MeshletBuilder.Build(mesh, settings);
        var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        text.Append("settings ").Append(Int(settings.MaxTriangles)).Append(' ').Append(Int(settings.MaxVertices)).Append(' ')
            .Append(Int(settings.GroupSize)).Append(' ').Append(Float(settings.SimplifyRatio)).Append(' ')
            .Append(Int(settings.FallbackTriangles)).Append(' ').Append(Int(settings.MaxLevels)).Append('\n');

        foreach (var position in mesh.Positions) {
            text.Append("position ").Append(Float(position.X)).Append(' ').Append(Float(position.Y)).Append(' ').Append(Float(position.Z)).Append('\n');
        }

        foreach (var texCoord in mesh.TexCoords) {
            text.Append("texcoord ").Append(Float(texCoord.X)).Append(' ').Append(Float(texCoord.Y)).Append('\n');
        }

        Line(text, "indices", mesh.Indices);

        foreach (var meshlet in built.Meshlets) {
            text.Append("meshlet ").Append(Int(meshlet.VertexOffset)).Append(' ').Append(Int(meshlet.VertexCount)).Append(' ')
                .Append(Int(meshlet.TriangleOffset)).Append(' ').Append(Int(meshlet.TriangleCount));

            foreach (var value in (float[])[
                         meshlet.Bounds.Minimum.X, meshlet.Bounds.Minimum.Y, meshlet.Bounds.Minimum.Z,
                         meshlet.Bounds.Maximum.X, meshlet.Bounds.Maximum.Y, meshlet.Bounds.Maximum.Z,
                         meshlet.ConeAxis.X, meshlet.ConeAxis.Y, meshlet.ConeAxis.Z, meshlet.ConeCosine,
                         meshlet.Error, meshlet.ParentError
                     ]) {
                text.Append(' ').Append(Float(value));
            }

            foreach (var value in (int[])[meshlet.Level, meshlet.Group, meshlet.Source, meshlet.MaterialIndex, meshlet.FirstBone, meshlet.BoneCount]) {
                text.Append(' ').Append(Int(value));
            }

            text.Append('\n');
        }

        foreach (var group in built.Groups) {
            text.Append("group ").Append(Int(group.Level)).Append(' ').Append(Float(group.Error));

            foreach (var child in group.Children) {
                text.Append(' ').Append(Int(child));
            }

            text.Append(" |");

            foreach (var parent in group.Parents) {
                text.Append(' ').Append(Int(parent));
            }

            text.Append('\n');
        }

        Line(text, "vertices", built.Vertices);
        Line(text, "triangles", [..built.Triangles.Select(static corner => (int)corner)]);
        Line(text, "roots", built.Roots);
        text.Append("levels ").Append(Int(built.LevelCount)).Append('\n');
        Line(text, "fallback", built.Fallback);

        return text.ToString();
    }

    /// <summary>The seamed strip of <c>MeshSimplifierTests.ASeamIsNeverCollapsedInto</c>, line for line.</summary>
    internal static MeshletBuildInput Strip() {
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
