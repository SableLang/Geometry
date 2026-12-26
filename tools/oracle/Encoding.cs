// SPDX-License-Identifier: Apache-2.0

using System.Text;
using Vixen.Core.Imaging;
using Vixen.Core.Mathematics;
using Vixen.Editor.Assets.MeshMaps;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;
using static Geometry.Oracle.Text;

namespace Geometry.Oracle;

/// <summary>
///     The bake's 8-bit encoding and plane view (#30): what Vixen's editor's <c>MeshMapBake.Encode</c> and
///     <c>MeshMapPlanes.Of</c> made of the maps Vixen's own <c>MapBaker.Bake</c> measured on #53's targets.
/// </summary>
/// <remarks>
///     <para>
///         The encoding is a pure function of a <c>BakedMaps</c>, so what is written is the maps the bake gave
///         and what the encoding made of them: the Sable side reads the maps, encodes them itself, and holds
///         its bytes to these. Nothing on the Sable side bakes (that is #31).
///     </para>
///     <para>
///         Each bake is written to <c>encoding/{name}-{width}x{rows}.txt</c> in this file's own format.
///         <c>bake WIDTH ROWS SPACE DISPLACEMENT-RANGE CURVATURE-RANGE IDS-ARE-COLOURS ID-PALETTE</c>
///         (the space <c>tangent</c> or <c>object</c>, the palette Vixen's enum's number); then every map the
///         bake gave, a line a row, <c>f32 MAP ROW v ...</c> (three values a texel for a vector map) or
///         <c>i32 MAP ROW v ...</c> for the ids and the islands; then each image <c>Encode</c> made, decoded
///         from its PNG by Vixen's <c>PngCodec</c>, as <c>image USAGE SCALE CONTENT WIDTH HEIGHT</c>
///         (usage and content as Vixen's enums name them) and a line a row, <c>rgba ROW HEX</c>, four bytes a
///         pixel; then each plane <c>MeshMapPlanes.Of</c> made, <c>plane KIND CHANNELS SCALE SIGNED
///         RESOLUTION ROWS SAMPLES</c>. Floats are <c>float.ToString("R")</c>.
///     </para>
///     <para>
///         The targets are #53's, the unwrapped icosphere of 3 subdivisions and the hard box, baked from
///         smaller sources than #53's benchmarks use (an icosphere of 5 subdivisions, and one of 4 at
///         radius 1.2 round the box), since the encoding reads only the arrays: at 32² (and the box at
///         32 × 16, a wide bake) committed, and at 256² (the box at 256 × 128 too) in the sweep.
///     </para>
/// </remarks>
static class Encoding {
    static readonly MeshMaps Every =
        MeshMaps.All | MeshMaps.Opacity | MeshMaps.Edges | MeshMaps.Islands | MeshMaps.Borders | MeshMaps.Bounds
        | MeshMaps.Density;

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        var sphereSource = Baking.Icosphere(5, 1f);
        var sphere = Baking.Unwrapped(Baking.Icosphere(3, 1f));
        var boxSource = Baking.Icosphere(4, 1.2f);
        var box = Baking.HardBox();

        BakeSettings Sphere(int width, int rows) =>
            new() {
                Resolution = width,
                Height = rows == width ? null : rows,
                Maps = Every,
                OcclusionSamples = 16,
                Gutter = 2
            };

        BakeSettings Box(int width, int rows) =>
            new() {
                Resolution = width,
                Height = rows == width ? null : rows,
                Maps = Every,
                Space = BakeSpace.Object,
                SearchRadius = 0.5f,
                OcclusionSamples = 16,
                HeightRange = HeightRange.RayDistance,
                IdSource = BakeIdSource.Groups,
                IdPalette = IdPalette.HueShift,
                Gutter = 2
            };

        // Ids to tell apart (#283): the box's source in five groups, and in three shells.
        var grouped = Baking.Icosphere(4, 1.2f);
        var shelled = Baking.Icosphere(4, 1.2f);
        var shell = Baking.Icosphere(3, 0.95f);

        for (var face = 0; face < grouped.FaceCount; face++) {
            grouped.SetGroup(face, face * 5 / grouped.FaceCount + 2);
        }

        Baking.Added(shelled, shell, new(0.1f, 0f, 0f), shell.FaceCount);
        Baking.Added(shelled, shell, new(0f, 0.1f, 0f), shell.FaceCount);
        files["encoding/grouped-16x16.txt"] = Write(commit, Told(MapBaker.Bake(grouped, box, Box(16, 16))));
        files["encoding/shelled-16x16.txt"] = Write(commit, Told(MapBaker.Bake(shelled, box, Box(16, 16) with { IdSource = BakeIdSource.Shells })));

        foreach (var (width, rows, large) in (ReadOnlySpan<(int, int, bool)>)[(32, 32, false), (256, 256, true)]) {
            (large ? sweep : files)[$"encoding/sphere-{width}x{rows}.txt"] =
                Write(commit, MapBaker.Bake(sphereSource, sphere, Sphere(width, rows)));
        }

        foreach (var (width, rows, large) in (ReadOnlySpan<(int, int, bool)>)[
                     (32, 32, false), (32, 16, false), (256, 256, true), (256, 128, true)
                 ]) {
            (large ? sweep : files)[$"encoding/hard-box-{width}x{rows}.txt"] =
                Write(commit, MapBaker.Bake(boxSource, box, Box(width, rows)));
        }
    }

    /// <summary>The bake, whose id map has three ids or more.</summary>
    static BakedMaps Told(BakedMaps maps) =>
        maps.Ids!.Where(static id => id >= 0).Distinct().Count() >= 3 ? maps : throw new InvalidOperationException("an id map with fewer than three ids");

    static string Write(string commit, BakedMaps maps) {
        var text = new StringBuilder();

        text.Append(Text.Header(commit));
        text.Append("bake ").Append(Int(maps.Resolution)).Append(' ').Append(Int(maps.Rows)).Append(' ')
            .Append(maps.Space == BakeSpace.Tangent ? "tangent" : "object").Append(' ')
            .Append(Float(maps.DisplacementRange)).Append(' ').Append(Float(maps.CurvatureRange)).Append(' ')
            .Append(maps.IdsAreColours ? '1' : '0').Append(' ').Append(Int((int)maps.IdPalette)).Append('\n');

        var width = maps.Resolution;

        Vectors(text, "normals", width, maps.Normals);
        Scalars(text, "displacement", width, maps.Displacement);
        Scalars(text, "occlusion", width, maps.AmbientOcclusion);
        Vectors(text, "bent", width, maps.BentNormal);
        Scalars(text, "curvature", width, maps.Curvature);
        Scalars(text, "thickness", width, maps.Thickness);
        Vectors(text, "position", width, maps.Position);
        Vectors(text, "world", width, maps.WorldNormal);
        Labels(text, "ids", width, maps.Ids);
        Scalars(text, "opacity", width, maps.Opacity);
        Scalars(text, "edges", width, maps.Edges);
        Labels(text, "islands", width, maps.Islands);
        Scalars(text, "borders", width, maps.Borders);
        Vectors(text, "bounds", width, maps.Bounds);
        Scalars(text, "density", width, maps.Density);

        foreach (var image in MeshMapBake.Encode(maps)) {
            var decoded = PngCodec.Decode(image.Png);

            text.Append("image ").Append(image.Usage).Append(' ').Append(Float(image.Scale)).Append(' ')
                .Append(image.Settings.Content).Append(' ').Append(Int(decoded.Width)).Append(' ')
                .Append(Int(decoded.Height)).Append('\n');

            for (var row = 0; row < decoded.Height; row++) {
                text.Append("rgba ").Append(Int(row)).Append(' ')
                    .Append(Convert.ToHexStringLower(decoded.Pixels, row * decoded.Width * 4, decoded.Width * 4))
                    .Append('\n');
            }
        }

        foreach (var plane in MeshMapPlanes.Of(maps)) {
            text.Append("plane ").Append(plane.Kind).Append(' ').Append(Int(plane.Channels)).Append(' ')
                .Append(Float(plane.Scale)).Append(' ').Append(plane.Signed ? '1' : '0').Append(' ')
                .Append(Int(plane.Resolution)).Append(' ').Append(Int(plane.Rows)).Append(' ')
                .Append(Int(plane.Samples.Length)).Append('\n');
        }

        return text.ToString();
    }

    static void Scalars(StringBuilder text, string name, int width, IReadOnlyList<float>? values) {
        if (values is null) {
            return;
        }

        for (var row = 0; row * width < values.Count; row++) {
            text.Append("f32 ").Append(name).Append(' ').Append(Int(row));

            for (var at = row * width; at < Math.Min(values.Count, (row + 1) * width); at++) {
                text.Append(' ').Append(Float(values[at]));
            }

            text.Append('\n');
        }
    }

    static void Vectors(StringBuilder text, string name, int width, IReadOnlyList<Vector3>? values) {
        if (values is null) {
            return;
        }

        for (var row = 0; row * width < values.Count; row++) {
            text.Append("f32 ").Append(name).Append(' ').Append(Int(row));

            for (var at = row * width; at < Math.Min(values.Count, (row + 1) * width); at++) {
                var value = values[at];

                text.Append(' ').Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append(' ')
                    .Append(Float(value.Z));
            }

            text.Append('\n');
        }
    }

    static void Labels(StringBuilder text, string name, int width, IReadOnlyList<int>? values) {
        if (values is null) {
            return;
        }

        for (var row = 0; row * width < values.Count; row++) {
            text.Append("i32 ").Append(name).Append(' ').Append(Int(row));

            for (var at = row * width; at < Math.Min(values.Count, (row + 1) * width); at++) {
                text.Append(' ').Append(Int(values[at]));
            }

            text.Append('\n');
        }
    }
}
