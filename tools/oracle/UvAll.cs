// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Uv;
using Vixen.Geometry.Uv.Tests;

namespace Geometry.Oracle;

/// <summary>
///     The whole unwrap (#27): <c>UvUnwrap.All</c> on shapes of its tests' <c>ShapeCorpus</c> and on small shapes of
///     each kind their <c>SurfaceSpace</c> draws from, at the defaults, 256 texels and a margin of 2.
/// </summary>
/// <remarks>
///     Two files per mesh. <c>uv-all/{name}.txt</c> is the mesh, in <c>OracleData</c>'s format, called <c>input</c>.
///     <c>uv-all/{name}-all.txt</c> is this file's own, one record per line, a float as its IEEE bits in hex:
///     <c>island SCALE CORNER X Y ...</c> per island, as <c>Flatten</c> gave it to the packer, so that the Sable side
///     packs and measures Vixen's own; <c>uvs X Y ...</c>, a coordinate per corner; and <c>report CHARTS COMPACTNESS
///     CONVEXITY SEAM NORMALIZED JAGGEDNESS PACKING EFFECTIVE</c>.
/// </remarks>
static class UvAll {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        Case(commit, files, "strip", ShapeCorpus.Strip());
        Case(commit, files, "grouped-plate", ShapeCorpus.GroupedPlate());
        Case(commit, files, "two-islands", ShapeCorpus.TwoIslands());
        Case(commit, files, "one-triangle", ShapeCorpus.OneTriangle());
        Case(commit, files, "cylinder-closed", ShapeCorpus.CylinderClosed());
        Case(commit, files, "dumbbell", ShapeCorpus.Dumbbell(1f, 12, 14));

        foreach (var (kind, sides, steps) in new[] {
            (ShapeKind.Box, 4, 1), (ShapeKind.Cylinder, 6, 2), (ShapeKind.Cone, 5, 2), (ShapeKind.Sphere, 8, 3),
            (ShapeKind.Capsule, 7, 3), (ShapeKind.Torus, 8, 3), (ShapeKind.Stairs, 5, 3), (ShapeKind.Ramp, 4, 1),
            (ShapeKind.Arch, 6, 2), (ShapeKind.Pipe, 8, 1), (ShapeKind.DoorFrame, 5, 2)
        }) {
            Case(commit, files, $"shape-{kind.ToString().ToLowerInvariant()}", MeshShapes.Create(ShapeParameters.Default(kind) with { Sides = sides, Steps = steps }));
        }
    }

    static void Case(string commit, SortedDictionary<string, string> files, string name, EditMesh mesh) {
        var writer = new OracleWriter(commit);

        writer.Mesh("input", mesh);
        files[$"uv-all/{name}.txt"] = writer.ToString();

        var settings = new UvSettings();
        var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        foreach (var island in UvUnwrap.Flatten(mesh, UvUnwrap.Charts(mesh, settings), settings)) {
            text.Append("island ").Append(Bits(island.Scale));

            for (var slot = 0; slot < island.Corners.Count; slot++) {
                text.Append(' ').Append(island.Corners[slot].ToString(CultureInfo.InvariantCulture)).Append(' ').Append(Bits(island.Coordinates[slot].X)).Append(' ').Append(Bits(island.Coordinates[slot].Y));
            }

            text.Append('\n');
        }

        var report = UvUnwrap.All(mesh, settings, new() { Resolution = 256, Margin = 2 }, out var uvs);

        text.Append("uvs");

        foreach (var uv in uvs) {
            text.Append(' ').Append(Bits(uv.X)).Append(' ').Append(Bits(uv.Y));
        }

        text.Append("\nreport ").Append(report.ChartCount.ToString(CultureInfo.InvariantCulture));

        foreach (var value in new[] { report.Compactness, report.Convexity, report.SeamLength, report.SeamLengthNormalized, report.BoundaryJaggedness, report.PackingEfficiency, report.EffectiveEfficiency }) {
            text.Append(' ').Append(Bits(value));
        }

        files[$"uv-all/{name}-all.txt"] = text.Append('\n').ToString();
    }

    static string Bits(float value) => BitConverter.SingleToUInt32Bits(value).ToString("x8", CultureInfo.InvariantCulture);
}
