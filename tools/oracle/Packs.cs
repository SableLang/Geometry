// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Core.Threading;
using Vixen.Geometry.Uv;
using Vixen.Geometry.Uv.Tests;

namespace Geometry.Oracle;

/// <summary>
///     The unwrapper's packer (#26): where <c>UvUnwrap.Pack</c> puts the islands of its tests' <c>IslandCorpus</c>, and
///     of <c>UvPackMarginTests</c>' grazing set, at every quality and every overflow.
/// </summary>
/// <remarks>
///     One file per set of islands, one record per line, a float as its IEEE bits in hex: <c>island SCALE X Y ...</c>
///     per island, which is the fan from the origin to these points in turn, so the Sable side packs Vixen's own points
///     (<c>empty SCALE</c> for the triangle without an area); then per pack <c>pack QUALITY OVERFLOW RESOLUTION MARGIN
///     ROTATIONS DENSITY CORE-LIMIT</c> (the quality and the overflow as their bytes) and either <c>refused</c> or
///     <c>place X Y SCALE ROTATION TILE-X</c> per island and <c>report PACKING EFFECTIVE MINIMUM MEAN MAXIMUM
///     VARIANCE</c>.
/// </remarks>
static class Packs {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        // The two larger sets are ten minutes' packing on one thread, and Vixen's own tests hold it to one answer on any number.
        using var scheduler = new JobScheduler();

        Set(scheduler, commit, files, "trellis-180", IslandCorpus.Trellis(180), 512, 4, 64, 900f);
        Set(scheduler, commit, files, "grazing", [..Grazing.Select(Build)], 256, 1, 64, 500f);
        Set(scheduler, commit, sweep, "trellis-422", IslandCorpus.Trellis(422), 2048, 4, 1024, 3000f);

        // Fewer than Vixen's 64 tiles: past them it scales the islands, and the port goes on to 100 (#6).
        Set(scheduler, commit, sweep, "trellis-3000", IslandCorpus.Trellis(3000, 0x5150u), 1024, 2, 256, 500f);
    }

    static void Set(JobScheduler scheduler, string commit, SortedDictionary<string, string> into, string name, UvIsland[] islands, int resolution, int margin, int core, float density) {
        var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        foreach (var island in islands) {
            var points = island.Coordinates;

            if (points.Count == 3) {
                text.Append("empty ").Append(Bits(island.Scale)).Append('\n');
                continue;
            }

            text.Append("island ").Append(Bits(island.Scale));

            for (var corner = 1; corner < points.Count; corner += 3) {
                text.Append(' ').Append(Bits(points[corner].X)).Append(' ').Append(Bits(points[corner].Y));
            }

            text.Append('\n');
        }

        foreach (var quality in Enum.GetValues<PackQuality>()) {
            Pack(scheduler, text, islands, new() { Resolution = resolution, Margin = margin, Quality = quality, CoreLimit = core });
            Pack(scheduler, text, islands, new() { Resolution = resolution, Margin = margin, Quality = quality, CoreLimit = core, Rotations = 1 });

            foreach (var overflow in Enum.GetValues<PackOverflow>()) {
                Pack(scheduler, text, islands, new() { Resolution = resolution, Margin = margin, Quality = quality, CoreLimit = core, Overflow = overflow, TexelDensity = density });
            }
        }

        into[$"packs/{name}.txt"] = text.ToString();
    }

    static void Pack(JobScheduler scheduler, StringBuilder text, UvIsland[] islands, PackSettings settings) {
        text.Append(CultureInfo.InvariantCulture, $"pack {(int)settings.Quality} {(int)settings.Overflow} {settings.Resolution} {settings.Margin} {settings.Rotations} {Bits(settings.TexelDensity)} {settings.CoreLimit}\n");

        IReadOnlyList<UvPlacement> placements;
        UvReport report;

        try {
            placements = UvUnwrap.Pack(islands, settings, scheduler, out report);
        } catch (InvalidOperationException) {
            text.Append("refused\n");
            return;
        }

        foreach (var placement in placements) {
            text.Append(CultureInfo.InvariantCulture, $"place {Bits(placement.Offset.X)} {Bits(placement.Offset.Y)} {Bits(placement.Scale)} {placement.Rotation} {placement.Tile.X}\n");
        }

        var density = report.TexelDensity;

        text.Append(CultureInfo.InvariantCulture, $"report {Bits(report.PackingEfficiency)} {Bits(report.EffectiveEfficiency)} {Bits(density.Minimum)} {Bits(density.Mean)} {Bits(density.Maximum)} {Bits(density.Variance)}\n");
    }

    static string Bits(float value) => BitConverter.SingleToUInt32Bits(value).ToString("x8", CultureInfo.InvariantCulture);

    // IslandSpace.Build, for the shapes below.
    static UvIsland Build((string Shape, int Corners, float Size, float Aspect, float Scale) recipe) {
        if (recipe.Shape == "Degenerate") {
            return new([Vector2.Zero, Vector2.Zero, Vector2.Zero], [0, 1, 2], Vector2.Zero, Vector2.Zero, recipe.Scale);
        }

        var corners = recipe.Shape == "Rectangle" ? 4 : Math.Max(3, recipe.Corners);
        var thin = recipe.Shape == "Sliver" ? 0.02f : 1f;
        var points = new Vector2[corners];

        for (var corner = 0; corner < corners; corner++) {
            var angle = MathF.Tau * corner / corners;
            var reach = recipe.Shape == "Star" && corner % 3 == 2 ? recipe.Size * 0.3f : recipe.Size;

            points[corner] = new(reach * recipe.Aspect * MathF.Cos(angle), reach * thin * MathF.Sin(angle));
        }

        var coordinates = new List<Vector2>();
        var minimum = Vector2.Zero;
        var maximum = Vector2.Zero;

        for (var corner = 0; corner < corners; corner++) {
            var point = points[corner];

            coordinates.AddRange([Vector2.Zero, point, points[(corner + 1) % corners]]);
            minimum = new(MathF.Min(minimum.X, point.X), MathF.Min(minimum.Y, point.Y));
            maximum = new(MathF.Max(maximum.X, point.X), MathF.Max(maximum.Y, point.Y));
        }

        return new(coordinates, [..Enumerable.Range(0, coordinates.Count)], minimum, maximum, recipe.Scale);
    }

    // UvPackMarginTests.GrazingSet, which is private there.
    static readonly (string Shape, int Corners, float Size, float Aspect, float Scale)[] Grazing = [
        ("Sliver", 4, 0.06556703f, 3.967721f, 1.7229552f),
        ("Rectangle", 15, 0.020131536f, 0.49642515f, 1f),
        ("Star", 16, 0.06434888f, 2f, 1.2123733f),
        ("Rectangle", 11, 0.03488314f, 4f, 4f),
        ("Star", 10, 0.020585429f, 4f, 4f),
        ("Star", 16, 0.02f, 4f, 2.765335f),
        ("Sliver", 11, 0.02f, 2.4848485f, 2f),
        ("Star", 12, 0.02000145f, 1f, 2.6153846f),
        ("Degenerate", 8, 0.36f, 0.7199445f, 2.463622f),
        ("Rectangle", 11, 0.02f, 2f, 0.43243244f),
        ("Convex", 9, 0.02f, 1.0344827f, 0.8611111f),
        ("Rectangle", 10, 0.02f, 0.33333334f, 0.31666493f),
        ("Star", 4, 0.02f, 2.7232404f, 2f),
        ("Sliver", 18, 0.02f, 2f, 2.5114422f),
        ("Star", 9, 0.02003208f, 1.7967691f, 2f),
        ("Convex", 10, 0.02f, 4f, 2.1734693f),
        ("Star", 7, 0.02f, 4f, 2f),
        ("Convex", 12, 0.03759621f, 2.4410696f, 2.5869584f),
        ("Convex", 3, 0.02f, 0.8779707f, 1.1561484f),
        ("Star", 18, 0.02f, 3.1549296f, 2.329678f),
        ("Star", 8, 0.02f, 3.896449f, 1f),
        ("Sliver", 14, 0.020290624f, 3f, 3f),
        ("Star", 11, 0.36f, 0.31641293f, 1.0647144f),
        ("Star", 20, 0.02111426f, 2.8444445f, 1.4874296f),
        ("Star", 7, 0.020000203f, 2.0495853f, 2f),
        ("Sliver", 16, 0.0871605f, 1f, 1.6153846f),
        ("Convex", 14, 0.27800378f, 1.939868f, 1.9150038f),
        ("Star", 19, 0.020024309f, 2.773241f, 3.868421f),
        ("Star", 7, 0.02f, 0.7691498f, 2.8818064f),
        ("Star", 5, 0.06406401f, 4f, 3.250784f),
        ("Star", 13, 0.02f, 4f, 0.6818182f),
        ("Convex", 6, 0.12375349f, 3.2615652f, 4f),
        ("Star", 7, 0.36f, 3.113914f, 0.5866232f),
        ("Star", 16, 0.36f, 1.9552239f, 3.0072827f),
        ("Rectangle", 4, 0.02f, 3f, 4f),
        ("Convex", 11, 0.14188454f, 0.299078f, 2f),
        ("Sliver", 11, 0.27414587f, 0.15701342f, 3.25f),
        ("Rectangle", 11, 0.020000054f, 4f, 0.65196896f),
        ("Star", 7, 0.02f, 4f, 1.147541f),
        ("Sliver", 16, 0.36f, 2f, 1.75f),
        ("Star", 14, 0.02f, 0.54f, 3.841535f),
        ("Rectangle", 9, 0.02f, 4f, 0.278481f),
        ("Star", 19, 0.020961424f, 3.8924818f, 2.1992288f),
        ("Star", 20, 0.02f, 0.3508772f, 2f),
        ("Rectangle", 3, 0.02f, 4f, 0.48394537f),
        ("Sliver", 5, 0.030593786f, 2.1532536f, 3.3161063f),
        ("Convex", 8, 0.02f, 2.5751057f, 2f),
        ("Rectangle", 4, 0.02f, 3.854467f, 1f),
        ("Sliver", 17, 0.02f, 1f, 2.2914767f),
        ("Convex", 17, 0.36f, 2.5450177f, 3.494382f),
        ("Star", 19, 0.027621089f, 2.1995559f, 2.5844157f),
        ("Convex", 8, 0.02f, 2f, 2.1153846f),
        ("Star", 8, 0.021786395f, 1.826087f, 3.53125f),
        ("Convex", 14, 0.02f, 0.90909094f, 3.0020266f),
        ("Convex", 6, 0.35731044f, 3f, 3.2083333f),
        ("Star", 10, 0.02f, 0.5125551f, 1f),
        ("Star", 20, 0.02f, 3.575f, 1f),
        ("Sliver", 18, 0.3224284f, 4f, 2f),
        ("Degenerate", 16, 0.020146875f, 3f, 1.1910112f),
        ("Convex", 11, 0.020544f, 1.6296296f, 2.5185523f),
        ("Star", 8, 0.17320006f, 1.4571066f, 0.3409091f),
    ];
}
