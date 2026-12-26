// SPDX-License-Identifier: Apache-2.0

using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;
using static Geometry.Oracle.Text;

namespace Geometry.Oracle;

/// <summary>
///     The bake itself (#31): what Vixen's <c>MapBaker.Bake</c> gives with the settings #31 brings that the
///     encoding's bakes (<see cref="Encoding" />) leave at their defaults — a cage, an automatic cage, the
///     skew and its map, the distance map, supersampling, the diffusion, the colors, the parts, the position
///     ranges, the culling of backfaces — on #53's targets.
/// </summary>
/// <remarks>
///     <para>
///         Each case is written to <c>bakes/{case}-{width}x{rows}.txt</c> in this file's own format.
///         <c>bake WIDTH ROWS COVERED DILATED DIFFUSED MISSED DISPLACEMENT-RANGE WARNINGS</c>, then
///         <c>box MINX MINY MINZ MAXX MAXY MAXZ</c>, the position box; then each map the bake gave, a line a
///         row: <c>i32 coverage ROW</c> (0 or 1 a texel), <c>f32 normals ROW ...</c>, <c>f32 displacement</c>,
///         <c>f32 position</c>, <c>f32 world</c>, <c>f32 opacity</c>, <c>i32 islands</c> and <c>f32 colour</c>
///         (four a texel). Floats are <c>float.ToString("R")</c>.
///     </para>
///     <para>
///         The meshes are built on the Sable side by generators that are Vixen's to the bit
///         (<c>BakeFixturesTests</c>): icospheres, the hard box and the unwrapping, so nothing but the
///         settings and the maps is written. At 32² committed, and at 256² in the sweep.
///     </para>
/// </remarks>
static class Bakes {
    public static readonly string[] Cases = [
        "cage", "automatic-cage", "supersampled", "diffused", "masked", "picture", "parts", "backfaces",
        "position-cube", "position-sphere", "position-none"
    ];

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        foreach (var name in Cases) {
            foreach (var (size, large) in (ReadOnlySpan<(int, bool)>)[(32, false), (256, true)]) {
                var (source, target, settings) = Case(name, size);

                var written = Write(commit, MapBaker.Bake(source, target, settings));

                if (name == "diffused" && written == Write(commit, MapBaker.Bake(source, target, settings with { Diffusion = false }))
                    || name == "backfaces" && written == Write(commit, MapBaker.Bake(source, target, settings with { IgnoreBackfaces = false }))) {
                    throw new InvalidOperationException($"bakes/{name} at {size} is the same without its setting");
                }

                (large ? sweep : files)[$"bakes/{name}-{size}x{size}.txt"] = written;
            }
        }
    }

    /// <summary>One case's meshes and settings; <c>MapBakerTests.bakeCase</c> builds the same.</summary>
    static (EditMesh Source, EditMesh Target, BakeSettings Settings) Case(string name, int size) {
        BakeSettings box = new() {
            Resolution = size,
            Space = BakeSpace.Object,
            SearchRadius = 0.5f,
            Gutter = 2,
            Maps = MeshMaps.Position | MeshMaps.WorldNormal | MeshMaps.Opacity | MeshMaps.Islands
        };
        BakeSettings sphere = new() {
            Resolution = size,
            Gutter = 2,
            Maps = MeshMaps.WorldNormal | MeshMaps.Opacity
        };

        return name switch {
            "cage" => (Baking.Icosphere(4, 1.2f), Baking.HardBox(), box with { Cage = Baking.HardBox(1.5f) }),
            "automatic-cage" => (
                Baking.Icosphere(4, 1f),
                Baking.Unwrapped(Baking.Icosphere(3, 1.02f)),
                sphere with {
                    AutomaticCage = true,
                    Units = BakeUnits.Absolute,
                    SearchRadius = 0.08f,
                    RearDistance = 0.05f,
                    Skew = 0.5f,
                    Maps = sphere.Maps | MeshMaps.Position
                }
            ),
            "supersampled" => (
                Baking.Icosphere(5, 1f),
                Baking.Unwrapped(Baking.Icosphere(3, 1f)),
                sphere with { Supersampling = 3, Gutter = 3 }
            ),
            "diffused" => (
                Baking.Icosphere(5, 1f),
                Baking.Unwrapped(Baking.Icosphere(3, 1f)),
                sphere with {
                    Gutter = 1,
                    Diffusion = true,
                    Maps = sphere.Maps | MeshMaps.Colour,
                    Colours = new(Corners(Baking.Icosphere(5, 1f)), [])
                }
            ),
            "masked" => (
                Baking.Icosphere(5, 1f),
                Baking.Unwrapped(Baking.Icosphere(3, 1f)),
                sphere with {
                    SearchRadius = 0.02f,
                    Skew = 0.8f,
                    SkewMap = new(2, [0f, 1f, 0.5f, 0.25f]),
                    DistanceMap = new(2, [0.5f, 1f, 0.25f, 0.75f])
                }
            ),
            "picture" => (
                Baking.Unwrapped(Baking.Icosphere(4, 1.2f)),
                Baking.HardBox(),
                box with { Maps = MeshMaps.Colour, Colours = new(null, [Ramp(8)]) }
            ),
            "parts" => (
                Baking.Icosphere(4, 1.2f),
                Baking.HardBox(),
                box with {
                    IgnoreBackfaces = true,
                    Parts = new(Alternating(Baking.Icosphere(4, 1.2f).FaceCount, 2), Alternating(6, 3))
                }
            ),
            // Half of a wider sphere round the source, inside out: struck from behind before it.
            "backfaces" => (
                Baking.Added(Baking.Icosphere(4, 1.2f), Baking.Icosphere(2, 1.4f), Vector3.Zero, Baking.Icosphere(2, 1.4f).FaceCount / 2, flipped: true),
                Baking.HardBox(),
                box with { IgnoreBackfaces = true }
            ),
            "position-cube" => (Baking.Icosphere(4, 1.2f), Baking.HardBox(), box with { PositionRange = PositionRange.Cube }),
            "position-sphere" => (Baking.Icosphere(4, 1.2f), Baking.HardBox(), box with { PositionRange = PositionRange.Sphere }),
            "position-none" => (Baking.Icosphere(4, 1.2f), Baking.HardBox(), box with { PositionRange = PositionRange.None }),
            _ => throw new ArgumentException(name)
        };
    }

    /// <summary>A color per corner: the absolute of its position, opaque.</summary>
    static Vector4[] Corners(EditMesh mesh) {
        var colours = new Vector4[mesh.CornerCount];

        for (var corner = 0; corner < colours.Length; corner++) {
            var point = mesh.Positions[mesh.Corners[corner]];

            colours[corner] = new(MathF.Abs(point.X), MathF.Abs(point.Y), MathF.Abs(point.Z), 1f);
        }

        return colours;
    }

    /// <summary><c>BakeCorrectionTests.Ramp</c>: a picture whose pixel is its own coordinate.</summary>
    static BakeImage Ramp(int side) {
        var pixels = new Vector4[side * side];

        for (var y = 0; y < side; y++) {
            for (var x = 0; x < side; x++) {
                pixels[y * side + x] = new((x + 0.5f) / side, (y + 0.5f) / side, 0f, 1f);
            }
        }

        return new(side, side, pixels);
    }

    /// <summary>Parts 0 to <paramref name="parts" /> − 1 in turn, one a face.</summary>
    static int[] Alternating(int count, int parts) => [..Enumerable.Range(0, count).Select(face => face % parts)];

    static string Write(string commit, BakedMaps maps) {
        var text = new StringBuilder();
        var width = maps.Resolution;

        text.Append(Text.Header(commit));
        text.Append("bake ").Append(Int(width)).Append(' ').Append(Int(maps.Rows)).Append(' ')
            .Append(Int(maps.Covered)).Append(' ').Append(Int(maps.Dilated)).Append(' ')
            .Append(Int(maps.Diffused)).Append(' ').Append(Int(maps.Missed)).Append(' ')
            .Append(Float(maps.DisplacementRange)).Append(' ').Append(Int(maps.Warnings.Count)).Append('\n');

        var box = maps.PositionBox;

        text.Append("box ").Append(Float(box.Minimum.X)).Append(' ').Append(Float(box.Minimum.Y)).Append(' ')
            .Append(Float(box.Minimum.Z)).Append(' ').Append(Float(box.Maximum.X)).Append(' ')
            .Append(Float(box.Maximum.Y)).Append(' ').Append(Float(box.Maximum.Z)).Append('\n');

        Rows(text, "i32 coverage", width, maps.Coverage.Count, at => maps.Coverage[at] ? "1" : "0");
        Rows(text, "f32 normals", width, maps.Normals.Count, at => Vector(maps.Normals[at]));
        Rows(text, "f32 displacement", width, maps.Displacement.Count, at => Float(maps.Displacement[at]));

        if (maps.Position is { } position) {
            Rows(text, "f32 position", width, position.Count, at => Vector(position[at]));
        }

        if (maps.WorldNormal is { } world) {
            Rows(text, "f32 world", width, world.Count, at => Vector(world[at]));
        }

        if (maps.Opacity is { } opacity) {
            Rows(text, "f32 opacity", width, opacity.Count, at => Float(opacity[at]));
        }

        if (maps.Islands is { } islands) {
            Rows(text, "i32 islands", width, islands.Count, at => Int(islands[at]));
        }

        if (maps.Colour is { } colour) {
            Rows(
                text,
                "f32 colour",
                width,
                colour.Count,
                at => Float(colour[at].X) + " " + Float(colour[at].Y) + " " + Float(colour[at].Z) + " "
                    + Float(colour[at].W)
            );
        }

        return text.ToString();
    }

    static void Rows(StringBuilder text, string name, int width, int count, Func<int, string> value) {
        for (var row = 0; row * width < count; row++) {
            text.Append(name).Append(' ').Append(Int(row));

            for (var at = row * width; at < Math.Min(count, (row + 1) * width); at++) {
                text.Append(' ').Append(value(at));
            }

            text.Append('\n');
        }
    }
}
