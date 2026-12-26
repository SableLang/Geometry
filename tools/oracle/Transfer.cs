// SPDX-License-Identifier: Apache-2.0

using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;
using Vixen.Geometry.Remeshing.Tests;
using static Geometry.Oracle.Text;

namespace Geometry.Oracle;

/// <summary>
///     The attribute transfer (#34): what Vixen's public <c>AttributeTransfer.Transfer</c> gave on the
///     remesh-free inputs of its own tests, Vixen's <c>TransferFixtures</c> grids compiled in as they are,
///     each at a thousandth, at one and at a thousand times scale.
/// </summary>
/// <remarks>
///     <para>
///         Each case is two files. <c>transfer/{name}.txt</c> is in <c>OracleData</c>'s format: the source
///         (<c>mesh source</c>, with its normals and texture coordinates where it has them), the target as
///         it went in (<c>mesh target</c>) and as the transfer left it (<c>mesh result</c>: groups,
///         smoothing, normals, texture coordinates). <c>transfer/{name}-channels.txt</c> is this file's own:
///         <c>settings KEEP-UVS MAX-INFLUENCES SMOOTHING-ANGLE TRANSFER-GROUPS</c> (flags 0 or 1), the
///         attributes given (<c>source-color r g b a</c> a source corner, <c>source-binding STRIDE</c> then
///         <c>source-influence BONE WEIGHT</c> each slot), and what came back (<c>color r g b a</c> a target
///         corner, <c>binding STRIDE</c> then <c>influence BONE WEIGHT</c> each slot, <c>unbound N</c>,
///         <c>smoothing-groups N</c>, <c>warning TEXT</c>). Floats are <c>float.ToString("R")</c>.
///     </para>
///     <para>
///         The cases: <c>groups</c>, <c>AttributeTransferTests.Answer</c>'s two-group 32-cell source with a
///         <c>Ramp</c> binding, and colors ramping along x, onto the 9-cell grid jittered by 0.3;
///         <c>fold</c>, its <c>Fold(12)</c> onto <c>Fold(5)</c>; <c>layers</c>, a 16-cell grid with texture
///         coordinates, leaning normals and colors onto a 5-cell grid jittered by 0.25; and, at one scale,
///         <c>over-full</c>, eight influences a vertex onto a limit of four; and a case for each other setting
///         (#276): that onto one and two (<c>influences-1</c>, <c>influences-2</c>), the fold in no smoothing group at
///         60 and 120 degrees (<c>angle-60</c>, <c>angle-120</c>), groups and texture coordinates there and not
///         taken (<c>groups-left</c>, <c>texcoords-left</c>), and a source bound over half of it (<c>unbound</c>).
///     </para>
/// </remarks>
static class Transfer {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        foreach (var scale in (ReadOnlySpan<float>)[1e-3f, 1f, 1e+3f]) {
            var label = Float(scale);

            {
                var source = TransferFixtures.Scaled(TransferFixtures.TwoGroups(32, 2f), scale);
                var target = TransferFixtures.Scaled(TransferFixtures.Grid(9, 2f, static _ => 0, 0.3f), scale);
                var attributes = new SourceAttributes {
                    Colors = Ramped(source, scale),
                    Weights = TransferFixtures.Ramp(source, 2f * scale)
                };

                Case(commit, files, $"groups-{label}", source, attributes, target, new());
            }

            Case(
                commit,
                files,
                $"fold-{label}",
                TransferFixtures.Scaled(Fold(12), scale),
                SourceAttributes.None,
                TransferFixtures.Scaled(Fold(5), scale),
                new()
            );

            {
                var source = TransferFixtures.Scaled(TransferFixtures.Grid(16, 2f, static _ => 0), scale);
                var normals = new Vector3[source.CornerCount];
                var coordinates = new Vector2[source.CornerCount];

                for (var corner = 0; corner < source.CornerCount; corner++) {
                    var point = source.Positions[source.Corners[corner]] / scale;

                    normals[corner] = Vector3.Normalize(new(point.X * 0.3f, point.Y * 0.2f, 1f));
                    coordinates[corner] = new(point.X / 2f + 0.5f, point.Y / 2f + 0.5f);
                }

                source.SetNormals(normals);
                source.SetTexCoords(coordinates);

                var target = TransferFixtures.Scaled(TransferFixtures.Grid(5, 2f, static _ => 0, 0.25f), scale);

                Case(commit, files, $"layers-{label}", source, new() { Colors = Ramped(source, scale) }, target, new());
            }
        }

        {
            var source = TransferFixtures.Grid(4, 2f, static _ => 0);
            var influences = new SkinInfluence[source.PositionCount * 8];

            for (var vertex = 0; vertex < source.PositionCount; vertex++) {
                for (var bone = 0; bone < 8; bone++) {
                    influences[vertex * 8 + bone] = new(bone, (8 - bone) / 36f);
                }
            }

            Case(
                commit,
                files,
                "over-full-1",
                source,
                new() { Weights = new() { Influences = influences, Stride = 8 } },
                TransferFixtures.Grid(2, 2f, static _ => 0),
                new() { MaxInfluences = 4 }
            );

            // The other settings, one at a time (#276).
            foreach (var limit in (int[])[1, 2]) {
                Case(
                    commit,
                    files,
                    $"influences-{limit}",
                    source,
                    new() { Weights = new() { Influences = influences, Stride = 8 } },
                    TransferFixtures.Grid(2, 2f, static _ => 0),
                    new() { MaxInfluences = limit }
                );
            }
        }

        foreach (var angle in (float[])[60f, 120f]) {
            Case(commit, files, $"angle-{Float(angle)}", Unsmoothed(Fold(12)), SourceAttributes.None, Unsmoothed(Fold(5)), new() { SmoothingAngle = angle });
        }

        Case(commit, files, "groups-left", TransferFixtures.TwoGroups(12, 2f), SourceAttributes.None, TransferFixtures.Grid(9, 2f, static _ => 0, 0.3f), new() { TransferGroups = false });

        {
            var source = TransferFixtures.Grid(8, 2f, static _ => 0);

            source.SetTexCoords([..source.Corners.ToArray().Select(corner => new Vector2(source.Positions[corner].X / 2f + 0.5f, source.Positions[corner].Y / 2f + 0.5f))]);
            Case(commit, files, "texcoords-left", source, SourceAttributes.None, TransferFixtures.Grid(5, 2f, static _ => 0, 0.25f), new() { KeepTexCoords = false });
        }

        {
            // Half of the source's vertices are bound to nothing.
            var source = TransferFixtures.Grid(8, 2f, static _ => 0);
            var given = TransferFixtures.Ramp(source, 2f);
            var influences = given.Influences.ToArray();

            for (var vertex = 0; vertex < source.PositionCount; vertex++) {
                if (source.Positions[vertex].X > 0f) {
                    Array.Clear(influences, vertex * given.Stride, given.Stride);
                }
            }

            Case(commit, files, "unbound", source, new() { Weights = new() { Influences = influences, Stride = given.Stride } }, TransferFixtures.Grid(5, 2f, static _ => 0, 0.25f), new());
        }
    }

    static void Case(
        string commit,
        SortedDictionary<string, string> files,
        string name,
        EditMesh source,
        SourceAttributes attributes,
        EditMesh target,
        TransferSettings settings
    ) {
        var meshes = new OracleWriter(commit);

        meshes.Mesh("source", source);
        meshes.Mesh("target", target);

        var result = AttributeTransfer.Transfer(source, attributes, target, settings);

        meshes.Mesh("result", target);
        files[$"transfer/{name}.txt"] = meshes.ToString();

        var text = new StringBuilder();

        text.Append(Text.Header(commit));
        text.Append("settings ")
            .Append(settings.KeepTexCoords ? '1' : '0')
            .Append(' ')
            .Append(Int(settings.MaxInfluences))
            .Append(' ')
            .Append(Float(settings.SmoothingAngle))
            .Append(' ')
            .Append(settings.TransferGroups ? '1' : '0')
            .Append('\n');

        foreach (var color in attributes.Colors) {
            Color(text, "source-color", color);
        }

        if (attributes.Weights is { } given) {
            Binding(text, "source-binding", "source-influence", given);
        }

        foreach (var color in result.Colors) {
            Color(text, "color", color);
        }

        if (result.Weights is { } weights) {
            Binding(text, "binding", "influence", weights);
        }

        text.Append("unbound ").Append(Int(result.UnboundVertices)).Append('\n');
        text.Append("smoothing-groups ").Append(Int(result.SmoothingGroups)).Append('\n');

        foreach (var warning in result.Warnings) {
            text.Append("warning ").Append(warning).Append('\n');
        }

        files[$"transfer/{name}-channels.txt"] = text.ToString();
    }

    /// <summary>A color per corner ramping along x, red and green apart so a swap is seen.</summary>
    static Vector4[] Ramped(EditMesh mesh, float scale) {
        var colors = new Vector4[mesh.CornerCount];

        for (var corner = 0; corner < mesh.CornerCount; corner++) {
            var point = mesh.Positions[mesh.Corners[corner]] / scale;

            colors[corner] = new(point.X / 2f + 0.5f, 0.5f - point.Y / 4f, 0.25f, 1f);
        }

        return colors;
    }

    static EditMesh Unsmoothed(EditMesh mesh) {
        for (var face = 0; face < mesh.FaceCount; face++) {
            mesh.SetSmoothing(face, 0);
        }

        return mesh;
    }

    /// <summary>AttributeTransferTests.Fold, which is private to Vixen's test class, as it is.</summary>
    static EditMesh Fold(int cells) {
        var mesh = new EditMesh();
        var indices = new int[2 * cells + 1, cells + 1];

        for (var i = 0; i <= 2 * cells; i++) {
            for (var j = 0; j <= cells; j++) {
                var t = (float)i / cells - 1f;
                var y = (float)j / cells - 0.5f;

                indices[i, j] = mesh.AddPosition(t < 0f ? new(0f, y, -t) : new(t, y, 0f));
            }
        }

        for (var i = 0; i < 2 * cells; i++) {
            for (var j = 0; j < cells; j++) {
                mesh.AddFace(
                    [indices[i, j], indices[i + 1, j], indices[i + 1, j + 1], indices[i, j + 1]],
                    0,
                    i < cells ? 1 : 2
                );
            }
        }

        return mesh;
    }

    static void Color(StringBuilder text, string keyword, Vector4 color) =>
        text.Append(keyword)
            .Append(' ')
            .Append(Float(color.X))
            .Append(' ')
            .Append(Float(color.Y))
            .Append(' ')
            .Append(Float(color.Z))
            .Append(' ')
            .Append(Float(color.W))
            .Append('\n');

    static void Binding(StringBuilder text, string head, string keyword, SkinBinding binding) {
        text.Append(head).Append(' ').Append(Int(binding.Stride)).Append('\n');

        foreach (var influence in binding.Influences) {
            text.Append(keyword).Append(' ').Append(Int(influence.Bone)).Append(' ').Append(Float(influence.Weight)).Append('\n');
        }
    }
}
