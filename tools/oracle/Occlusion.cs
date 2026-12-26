// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;
using Vixen.Geometry.Remeshing.Tests;
using static Geometry.Oracle.Text;

namespace Geometry.Oracle;

/// <summary>
///     The bake's measurements (#32): what Vixen's internal <c>HemisphereSampler</c> gives, reached by
///     reflection, and what its public <c>MapBaker.Bake</c> made of the occlusion, the bent normal, the thickness
///     and the curvature on scenes where they are not all one value.
/// </summary>
/// <remarks>
///     <para>
///         <c>occlusion/sampler.txt</c> is a record a line: <c>turn TEXEL T</c> (<c>Turn</c>), <c>product TEXEL
///         SAMPLES AT T</c> (<c>Turn(TEXEL * SAMPLES + AT)</c> in C#'s wrapping <c>int</c>, as the curvature by
///         rays takes it), <c>local INDEX COUNT TURN SPREAD UNIFORM X Y Z</c> (<c>Local</c>, uniform 0 or 1) and
///         <c>basis NX NY NZ TX TY TZ BX BY BZ</c> (<c>Basis</c>).
///     </para>
///     <para>
///         <c>occlusion/{name}-{size}x{size}.txt</c> is a bake: <c>bake WIDTH ROWS COVERED MISSED
///         CURVATURE-RANGE</c>, then a line a row of each map the bake gave, <c>i32 coverage ROW v ...</c>,
///         <c>f32 occlusion ROW v ...</c>, <c>f32 bent ROW x y z ...</c>, <c>f32 thickness ROW v ...</c> and
///         <c>f32 curvature ROW v ...</c>. At 32² committed, at 128² in the sweep. The scenes are Vixen's tests':
///         <c>MeshMapTests</c>' floor under a ceiling two units up over <c>+x</c> (<c>Roofed</c>, copied here),
///         baked plain, with a smooth falloff, the uniform density in a 60° cone and a ground plane, and with a
///         linear falloff, a minimum distance, backfaces ignored and supersampling in tangent space; and
///         <c>RayCurvatureTests</c>' ridge by rays and <c>NormalMapCurvatureTests</c>' dome from the normal map
///         in either space (<c>Ridge</c>, <c>Domed</c>, <c>Low</c>, copied here). The sphere and the hard box,
///         with the curvature from the mesh, are <c>Encoding.cs</c>'s.
///     </para>
///     <para>Floats are <c>float.ToString("R")</c>.</para>
/// </remarks>
static class Occlusion {
    public static readonly string[] Cases = [
        "roofed", "roofed-smooth", "roofed-linear", "roofed-linear-single", "closed", "ridge-rays", "dome-normal-map", "dome-normal-map-object"
    ];

    static readonly Type Sampler =
        typeof(MapBaker).Assembly.GetType("Vixen.Geometry.Remeshing.HemisphereSampler", throwOnError: true)!;

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        files["occlusion/sampler.txt"] = Samples(commit);

        foreach (var name in Cases) {
            foreach (var (size, large) in (ReadOnlySpan<(int, bool)>)[(32, false), (128, true)]) {
                var (source, target, settings) = Case(name, size);

                (large ? sweep : files)[$"occlusion/{name}-{size}x{size}.txt"] =
                    Write(commit, MapBaker.Bake(source, target, settings));
            }
        }
    }

    static string Samples(string commit) {
        var local = Sampler.GetMethod(
            "Local",
            BindingFlags.Public | BindingFlags.Static,
            [typeof(int), typeof(int), typeof(float), typeof(float), typeof(bool)]
        )!;
        var turn = Sampler.GetMethod("Turn", BindingFlags.Public | BindingFlags.Static)!;
        var basis = Sampler.GetMethod("Basis", BindingFlags.Public | BindingFlags.Static)!;
        var text = new StringBuilder();

        text.Append(Text.Header(commit));

        foreach (var texel in (int[])[0, 1, 2, 3, 7, 1000, 65535, 65536, 1048575, 16777216, int.MaxValue, -1, int.MinValue]) {
            text.Append("turn ").Append(Int(texel)).Append(' ').Append(Float((float)turn.Invoke(null, [texel])!)).Append('\n');
        }

        foreach (var (texel, samples, at) in (ReadOnlySpan<(int, int, int)>)[
                     (0, 1, 0), (5, 4, 3), (1048575, 4, 3), (8192 * 8192, 64, 3), (8192 * 8192 - 1, 64, 63),
                     (5000000, 1000, 7)
                 ]) {
            var wrapped = unchecked(texel * samples + at);

            text.Append("product ").Append(Int(texel)).Append(' ').Append(Int(samples)).Append(' ').Append(Int(at))
                .Append(' ').Append(Float((float)turn.Invoke(null, [wrapped])!)).Append('\n');
        }

        foreach (var (count, spin, spread, uniform) in (ReadOnlySpan<(int, float, float, bool)>)[
                     (64, 0f, 1f, false), (64, 0.37f, 1f, false), (16, 0.9f, 1f, true), (64, 0.25f, 0.25f, false),
                     (64, 0.61f, 0.75f, true), (7, 0.5f, 0.0302f, false), (4096, 0.123f, 1f, false)
                 ]) {
            var step = Math.Max(1, count / 64);

            for (var index = 0; index < count; index += step) {
                var made = (Vector3)local.Invoke(null, [index, count, spin, spread, uniform])!;

                text.Append("local ").Append(Int(index)).Append(' ').Append(Int(count)).Append(' ').Append(Float(spin))
                    .Append(' ').Append(Float(spread)).Append(' ').Append(uniform ? '1' : '0').Append(' ')
                    .Append(Vector(made)).Append('\n');
            }
        }

        List<Vector3> normals = [Vector3.UnitZ, -Vector3.UnitZ, new(0f, 0f, -0f), Vector3.UnitX, -Vector3.UnitY];

        for (var index = 0; index < 32; index++) {
            normals.Add(
                Vector3.Normalize(
                    new((index * 37 % 101 + 1) / 51f - 1f, (index * 53 % 103) / 52f - 1f, (index * 71 % 107) / 53f - 1f)
                )
            );
        }

        foreach (var normal in normals) {
            var frame = ((Vector3, Vector3))basis.Invoke(null, [normal])!;

            text.Append("basis ").Append(Vector(normal)).Append(' ').Append(Vector(frame.Item1)).Append(' ')
                .Append(Vector(frame.Item2)).Append('\n');
        }

        return text.ToString();
    }

    static (EditMesh Source, EditMesh Target, BakeSettings Settings) Case(string name, int size) {
        BakeSettings roofed = new() {
            Resolution = size,
            Gutter = 2,
            Space = BakeSpace.Object,
            SearchRadius = 0.001f,
            Maps = MeshMaps.AmbientOcclusion | MeshMaps.BentNormal
        };
        BakeSettings curvature = new() {
            Resolution = size,
            Gutter = 2,
            Units = BakeUnits.Absolute,
            SearchRadius = 0.6f,
            RearDistance = 0.1f,
            Maps = MeshMaps.Curvature
        };

        return name switch {
            "roofed" => (Roofed(0f, 20f, 2f), Lifted(Baking.Unwrapped(Grid(4, 4f)), 0.01f), roofed),
            "roofed-smooth" => (
                Roofed(0f, 20f, 2f),
                Lifted(Baking.Unwrapped(Grid(4, 4f)), 0.01f),
                roofed with {
                    OcclusionFalloff = OcclusionFalloff.Smooth,
                    OcclusionDistribution = OcclusionDistribution.Uniform,
                    OcclusionSpread = 60f,
                    GroundPlane = true,
                    GroundOffset = 0.01f
                }
            ),
            // Two ceilings, one that faces the floor and one that faces away, of which ignoring backfaces drops the
            // second, near enough for a floor's texel to reach the one and not the other, or both.
            "roofed-linear" or "roofed-linear-single" => (
                Ceiling(Ceiling(Grid(4, 4f), 0f, 20f, 0.5f, down: true), -20f, 0f, 0.5f),
                Lifted(Baking.Unwrapped(Grid(4, 4f)), 0.01f),
                roofed with {
                    Space = BakeSpace.Tangent,
                    OcclusionFalloff = OcclusionFalloff.Linear,
                    OcclusionRadius = 0.02f,
                    OcclusionMinimum = 0.01f,
                    OcclusionIgnoresBackfaces = true,
                    OcclusionSamples = 16,
                    Supersampling = name == "roofed-linear" ? 2 : 1
                }
            ),
            // A closed source, so that there is a thickness: a ball that comes through the box's faces, and two
            // smaller ones out of its sides to shade it.
            "closed" => (
                Baking.Added(Baking.Added(Baking.Icosphere(4, 1.2f), Baking.Icosphere(3, 0.5f), new(1.1f, 0f, 0f), 1280), Baking.Icosphere(3, 0.5f), new(0f, 1.1f, 0f), 1280),
                Baking.HardBox(),
                roofed with {
                    SearchRadius = 0.5f,
                    OcclusionFalloff = OcclusionFalloff.Linear,
                    OcclusionDistribution = OcclusionDistribution.Uniform,
                    OcclusionSamples = 16,
                    Maps = roofed.Maps | MeshMaps.Thickness
                }
            ),
            "ridge-rays" => (
                Ridge(),
                Low(),
                curvature with {
                    CurvatureSource = CurvatureSource.Rays,
                    CurvatureSampling = 0.05f,
                    Maps = MeshMaps.Curvature | MeshMaps.AmbientOcclusion,
                    OcclusionSamples = 16
                }
            ),
            "dome-normal-map" => (Domed(), Low(), curvature with { CurvatureSource = CurvatureSource.NormalMap }),
            "dome-normal-map-object" => (
                Domed(),
                Low(),
                curvature with { CurvatureSource = CurvatureSource.NormalMap, Space = BakeSpace.Object }
            ),
            _ => throw new ArgumentException(name)
        };
    }

    static EditMesh Grid(int cells, float size) => TransferFixtures.Grid(cells, size, static _ => 0);

    static EditMesh Lifted(EditMesh mesh, float lift) {
        for (var vertex = 0; vertex < mesh.PositionCount; vertex++) {
            mesh.MovePosition(vertex, mesh.Positions[vertex] + new Vector3(0f, 0f, lift));
        }

        return mesh;
    }

    // ---- Vixen's test fixtures, copied ----

    /// <summary><c>MeshMapTests.Roofed</c>.</summary>
    static EditMesh Roofed(float low, float high, float height) => Ceiling(Grid(4, 4f), low, high, height);

    /// <summary>Its ceiling, over a mesh there is: facing up as there, or down.</summary>
    static EditMesh Ceiling(EditMesh mesh, float low, float high, float height, bool down = false) {
        var corners = new int[5, 5];

        for (var i = 0; i < 5; i++) {
            for (var j = 0; j < 5; j++) {
                corners[i, j] = mesh.AddPosition(new(low + (high - low) * i / 4f, -20f + 10f * j, height));
            }
        }

        for (var i = 0; i < 4; i++) {
            for (var j = 0; j < 4; j++) {
                int[] loop = [corners[i, j], corners[i + 1, j], corners[i + 1, j + 1], corners[i, j + 1]];

                if (down) {
                    Array.Reverse(loop);
                }

                mesh.AddFace(loop, 1);
            }
        }

        return mesh;
    }

    /// <summary><c>RayCurvatureTests.Low</c>, which is <c>NormalMapCurvatureTests.Low</c>.</summary>
    static EditMesh Low() => Baking.Unwrapped(Grid(4, 2f));

    /// <summary><c>RayCurvatureTests.Domed</c>, which is <c>NormalMapCurvatureTests.Domed</c> at radius one.</summary>
    static EditMesh Domed() {
        var mesh = Grid(160, 2f);
        const float Rim = 0.6f;
        var drop = MathF.Sqrt(1f - Rim * Rim);

        for (var vertex = 0; vertex < mesh.PositionCount; vertex++) {
            var point = mesh.Positions[vertex];
            var reach = point.X * point.X + point.Y * point.Y;
            var height = reach < Rim * Rim ? MathF.Sqrt(1f - reach) - drop : 0f;

            mesh.MovePosition(vertex, new(point.X, point.Y, height));
        }

        return mesh;
    }

    /// <summary><c>RayCurvatureTests.Ridge</c>.</summary>
    static EditMesh Ridge() {
        var mesh = Grid(160, 2f);

        for (var vertex = 0; vertex < mesh.PositionCount; vertex++) {
            var point = mesh.Positions[vertex];
            var height = MathF.Abs(point.Y) <= 0.4001f ? 0.2f : 0f;

            mesh.MovePosition(vertex, new(point.X, point.Y, height));
        }

        return mesh;
    }

    static string Write(string commit, BakedMaps maps) {
        var text = new StringBuilder();
        var width = maps.Resolution;

        text.Append(Text.Header(commit));
        text.Append("bake ").Append(Int(width)).Append(' ').Append(Int(maps.Rows)).Append(' ')
            .Append(Int(maps.Covered)).Append(' ').Append(Int(maps.Missed)).Append(' ')
            .Append(Float(maps.CurvatureRange)).Append('\n');

        Rows(text, "i32 coverage", width, maps.Coverage.Count, at => maps.Coverage[at] ? "1" : "0");

        if (maps.AmbientOcclusion is { } occlusion) {
            Varied("occlusion", maps, occlusion);
            Rows(text, "f32 occlusion", width, occlusion.Count, at => Float(occlusion[at]));
        }

        if (maps.BentNormal is { } bent) {
            Varied("bent", maps, bent);
            Rows(text, "f32 bent", width, bent.Count, at => Vector(bent[at]));
        }

        if (maps.Thickness is { } thickness) {
            Varied("thickness", maps, thickness);
            Rows(text, "f32 thickness", width, thickness.Count, at => Float(thickness[at]));
        }

        if (maps.Curvature is { } curvature) {
            Varied("curvature", maps, curvature);
            Rows(text, "f32 curvature", width, curvature.Count, at => Float(curvature[at]));
        }

        return text.ToString();
    }

    // A map that is one value over all that is covered compares nothing (#274).
    static void Varied<T>(string name, BakedMaps maps, IReadOnlyList<T> values) {
        if (Enumerable.Range(0, values.Count).Where(at => maps.Coverage[at]).Select(at => values[at]).Distinct().Take(2).Count() < 2) {
            throw new InvalidOperationException($"the {name} of an occlusion case is one value everywhere");
        }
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
