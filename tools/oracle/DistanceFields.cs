// SPDX-License-Identifier: Apache-2.0

using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Rendering.DistanceFields;
using Shapes = Vixen.Rendering.DistanceFields.Tests.Shapes;
using static Geometry.Oracle.Text;

namespace Geometry.Oracle;

/// <summary>
///     What Vixen's <see cref="MeshDistanceFieldBaker" /> bakes of the meshes of its own tests (#44): one
///     file a fixture, <c>distance-fields/{name}.txt</c>.
/// </summary>
/// <remarks>
///     <para>
///         The format is <c>Geometry.Testing</c>'s plain records, one a line: <c>position x y z</c> and
///         <c>triangle a b c</c> for the soup as Vixen's <c>Shapes</c> made it (so the Sable bake is
///         run on the same bits, and the Sable port of the shapes is checked against them);
///         <c>settings resolution expansion rays threshold</c>; then the field, <c>bounds</c> (minimum
///         then maximum), <c>resolution x y z</c>, and one <c>row</c> of X samples for each Y and Z,
///         Y fastest. Floats are <c>float.ToString("R")</c>.
///     </para>
/// </remarks>
static class DistanceFields {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        var box = Shapes.Box(new(0.5f, 0.4f, 0.3f));
        var sphere = Shapes.Sphere(1f, 32, 64);
        Vector3[] quad = [new(-1, -1, 0), new(1, -1, 0), new(1, 1, 0), new(-1, 1, 0)];
        Vector3[] flat = [new(-1, 0, -1), new(1, 0, -1), new(1, 0, 1), new(-1, 0, 1)];

        void Bake(string name, (Vector3[] Vertices, int[] Indices) mesh, DistanceFieldBuildSettings settings) =>
            files[$"distance-fields/{name}.txt"] = Write(commit, mesh.Vertices, mesh.Indices, settings);

        Bake("box-24", box, new() { Resolution = 24 });
        Bake("box-16", box, new() { Resolution = 16 });
        Bake("sphere-32-64-at-20", sphere, new() { Resolution = 20 });
        Bake("sphere-32-64-at-32", sphere, new() { Resolution = 32 });
        Bake("sphere-16-24-at-16", Shapes.Sphere(1f, 16, 24), new() { Resolution = 16 });
        Bake("open-box-24", Shapes.OpenBox(new(0.5f)), new() { Resolution = 24 });
        Bake("quad-12-64-half", (quad, [0, 1, 2, 0, 2, 3]), new() { Resolution = 12, SignRayCount = 64 });
        Bake("quad-12-64-quarter", (quad, [0, 1, 2, 0, 2, 3]), new() { Resolution = 12, SignRayCount = 64, BackfaceThreshold = 0.25f });
        Bake("flat-quad-8", (flat, [0, 2, 1, 0, 3, 2]), new() { Resolution = 8 });
        Bake("long-box-32", Shapes.Box(new(2f, 0.25f, 0.25f)), new() { Resolution = 32 });

        // The other expansions, and meshes that are not round the origin (#287).
        Bake("box-16-no-expansion", box, new() { Resolution = 16, BoundsExpansion = 0f });
        Bake("box-16-wide", box, new() { Resolution = 16, BoundsExpansion = 1.5f });
        Bake("box-16-away", Moved(box), new() { Resolution = 16 });
        Bake("sphere-16-24-away", Moved(Shapes.Sphere(1f, 16, 24)), new() { Resolution = 16, BoundsExpansion = 0.35f });

        static (Vector3[] Vertices, int[] Indices) Moved((Vector3[] Vertices, int[] Indices) mesh) =>
            ([..mesh.Vertices.Select(static vertex => vertex + new Vector3(7.25f, -3.1f, 12.7f))], mesh.Indices);
    }

    static string Write(string commit, Vector3[] vertices, int[] indices, DistanceFieldBuildSettings settings) {
        var field = MeshDistanceFieldBaker.Bake(vertices, indices, settings);
        var text = new StringBuilder();

        text.Append(Text.Header(commit));

        foreach (var vertex in vertices) {
            text.Append("position ").Append(Float(vertex.X)).Append(' ').Append(Float(vertex.Y)).Append(' ').Append(Float(vertex.Z)).Append('\n');
        }

        for (var at = 0; at < indices.Length; at += 3) {
            text.Append("triangle ").Append(Int(indices[at])).Append(' ').Append(Int(indices[at + 1])).Append(' ').Append(Int(indices[at + 2])).Append('\n');
        }

        text.Append("settings ").Append(Int(settings.Resolution)).Append(' ').Append(Float(settings.BoundsExpansion)).Append(' ')
            .Append(Int(settings.SignRayCount)).Append(' ').Append(Float(settings.BackfaceThreshold)).Append('\n');
        text.Append("bounds ")
            .Append(Float(field.Bounds.Minimum.X)).Append(' ').Append(Float(field.Bounds.Minimum.Y)).Append(' ').Append(Float(field.Bounds.Minimum.Z)).Append(' ')
            .Append(Float(field.Bounds.Maximum.X)).Append(' ').Append(Float(field.Bounds.Maximum.Y)).Append(' ').Append(Float(field.Bounds.Maximum.Z)).Append('\n');
        text.Append("resolution ").Append(Int(field.Resolution.X)).Append(' ').Append(Int(field.Resolution.Y)).Append(' ').Append(Int(field.Resolution.Z)).Append('\n');

        for (var z = 0; z < field.Resolution.Z; z++) {
            for (var y = 0; y < field.Resolution.Y; y++) {
                text.Append("row");

                for (var x = 0; x < field.Resolution.X; x++) {
                    text.Append(' ').Append(Float(field[x, y, z]));
                }

                text.Append('\n');
            }
        }

        return text.ToString();
    }
}
