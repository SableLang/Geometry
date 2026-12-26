// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Navigation;
using Vixen.Navigation.Baking;
using Vixen.Navigation.Tests;
using BenchmarkLevel = Vixen.Benchmarks.Navigation.Level;
using static Geometry.Oracle.Text;

namespace Geometry.Oracle;

/// <summary>
///     The first stages of Vixen's navmesh bake (#46) on the navigation fixture scenes: the solid
///     <c>Heightfield</c> after rasterization and after each of the three filters, and the
///     <c>CompactHeightfield</c> after it is built, after the carving volumes, after erosion, after the
///     painting volumes and after <c>BuildDistanceField</c>. One file a fixture,
///     <c>navigation/{name}.txt</c>.
/// </summary>
/// <remarks>
///     <para>
///         <c>Heightfield</c> and <c>CompactHeightfield</c> are internal to <c>Vixen.Navigation</c>, which
///         grants <c>InternalsVisibleTo</c> only to its own tests, so they are reached by reflection (their
///         span-taking methods through delegates made from the <see cref="MethodInfo" />); Vixen is not
///         changed. The stages run in <c>NavMeshBaker.BuildSurface</c> and <c>BuildTile</c>'s order, up to
///         where <c>BuildTile</c> discards the border and partitions (#47, #50).
///     </para>
///     <para>
///         The format, one record a line, floats <c>"R"</c>: <c>settings</c> (cell size, cell height,
///         agent height, radius, climb, slope, then the walkable area), <c>derived</c> (the walkable height,
///         climb and radius in cells), <c>bounds</c> (the field's volume, minimum then maximum),
///         <c>position x y z</c> and <c>triangle a b c</c> for the soup, and per volume
///         <c>volume KIND AREA MINY MAXY x y z ...</c> (its footprint), a cylinder's preceded by
///         <c>cylinder cx cy cz radius height segments</c>, what it was made from. Then <c>areas</c>,
///         <c>MarkWalkableTriangles</c>' area per triangle. Each heightfield stage is
///         <c>heightfield STAGE WIDTH DEPTH</c> and <c>areas</c>, every span's area in <c>x + z · width</c>
///         column order, bottom up; the rasterized field also writes <c>counts</c>, the spans per column,
///         and <c>spans</c>, every span's <c>min max drop</c> in the same order. The filters change only
///         areas, so after them the areas are all there is to compare.
///         Each compact stage is <c>compact STAGE</c> and <c>areas</c>; the built field also writes
///         <c>cells</c> (<c>index count</c> per column) and <c>spans</c> (<c>y drop height connections</c>
///         per span); the distance stage writes <c>distances</c> and <c>maximum-distance</c>.
///     </para>
///     <para>
///         A second file a fixture, <c>navigation-regions/{name}.txt</c>, holds the partition of that last
///         field (#47): per setting <c>regions PARTITIONING MINIMUM MERGE COUNT</c> (<c>minRegionArea</c>,
///         <c>mergeRegionArea</c> and <c>RegionCount</c> after it), then <c>ids</c>, the spans' regions,
///         and <c>areas</c>, their areas after it, both as runs, <c>value length ...</c>.
///     </para>
///     <para>
///         A third, <c>navigation-polys/{name}.txt</c>, holds the outlines and polygons of that field (#48)
///         partitioned at the settings' own region areas: per case <c>case PARTITIONING ERROR EDGE CORNERS</c>
///         (<c>maxError</c> and <c>maxEdgeLength</c> in columns, <c>maxVerticesPerPoly</c>), a
///         <c>contour REGION AREA x y z across ...</c> each, holes merged, then the <c>PolyMesh</c>:
///         <c>vertices</c>, <c>polys</c>, <c>neighbors</c>, <c>ids</c> and <c>areas</c>.
///     </para>
///     <para>
///         A fourth, <c>navigation-detail/{name}.txt</c>, holds the <c>PolyMeshDetail</c> of the first of each
///         partitioning's polygon meshes (#49), sampled every 0.9, 1.8 and 3.6 m: <c>detail PARTITIONING
///         DISTANCE ERROR</c> (in columns, and in sixteenths of a voxel), then <c>vertices</c>,
///         <c>triangles</c> and <c>polys</c> (first vertex, count, first triangle, count).
///     </para>
/// </remarks>
static class Navigation {
    const byte Water = 9;

    delegate void MarkWalkable(float slope, ReadOnlySpan<Vector3> vertices, ReadOnlySpan<int> indices, Span<byte> areas, byte walkableArea);

    delegate void Rasterize(ReadOnlySpan<Vector3> vertices, ReadOnlySpan<int> indices, ReadOnlySpan<byte> areas, int mergeThreshold);

    static readonly Assembly Assembly = typeof(NavMeshBuildSettings).Assembly;
    static readonly Type HeightfieldType = Assembly.GetType("Vixen.Navigation.Baking.Heightfield", true)!;
    static readonly Type SpanType = Assembly.GetType("Vixen.Navigation.Baking.HeightfieldSpan", true)!;
    static readonly Type CompactType = Assembly.GetType("Vixen.Navigation.Baking.CompactHeightfield", true)!;
    static readonly Type CellType = Assembly.GetType("Vixen.Navigation.Baking.CompactCell", true)!;
    static readonly Type CompactSpanType = Assembly.GetType("Vixen.Navigation.Baking.CompactSpan", true)!;

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        var defaults = new NavMeshBuildSettings { AgentRadius = 0.6f };
        var fine = defaults with { CellSize = 0.2f, CellHeight = 0.1f };

        void Bake(SortedDictionary<string, string> into, string name, NavTestGeometry geometry, NavMeshBuildSettings settings, NavAreaVolume[]? volumes = null, BoundingBox? bounds = null) =>
            Write(into, name, commit, geometry.Vertices.ToArray(), geometry.Indices.ToArray(), bounds ?? NavMeshBaker.Volume(geometry.Vertices, settings), settings, volumes ?? []);

        Bake(files, "floor-3", new NavTestGeometry().Floor(0, 0, 3, 3), defaults);
        Bake(files, "steep-wall", new NavTestGeometry().Wall(new(0, 0, 0), new(4, 10, 4)), defaults);
        Bake(files, "floor-10", new NavTestGeometry().Floor(0, 0, 10, 10), defaults);
        Bake(files, "floor-20", new NavTestGeometry().Floor(0, 0, 20, 20), defaults);
        Bake(files, "floor-box", new NavTestGeometry().Floor(0, 0, 10, 10).Box(new(4, 0, 4), new(6, 2, 6)), defaults);
        Bake(files, "floor-box-fine", new NavTestGeometry().Floor(0, 0, 10, 10).Box(new(4, 0, 4), new(6, 2, 6)), fine);
        Bake(files, "doughnut", new NavTestGeometry().Floor(0, 0, 10, 10).Floor(3, 3, 7, 7, 1f), defaults);
        Bake(files, "step-0.4", new NavTestGeometry().Floor(0, 0, 10, 5).Floor(0, 5, 10, 10, 0.4f).Wall(new(0, 0, 5), new(10, 0.4f, 5)), defaults);
        Bake(files, "step-2.5", new NavTestGeometry().Floor(0, 0, 10, 5).Floor(0, 5, 10, 10, 2.5f).Wall(new(0, 0, 5), new(10, 2.5f, 5)), defaults);
        // Ground that is not flat, small enough to commit: a hill and a dip steeper than Vixen's.
        Bake(files, "terrain-small", new NavTestGeometry().Terrain(0, 0, 9, 9, 18, static (x, z) => 0.9f * MathF.Sin(x / 1.5f) * MathF.Sin(z / 1.5f)), defaults);
        // Bars over the floor, of which those a step can reach are ground after all, and ramps a degree under and
        // over the slope an agent stands on; for the default agent, and for a small one that climbs less (#275).
        Bake(files, "curb-ramps", CurbRamps(45f), defaults);
        Bake(files, "curb-ramps-agent", CurbRamps(30f), new() {
            CellSize = 0.25f, CellHeight = 0.1f, AgentHeight = 1.2f, AgentRadius = 0.25f, AgentMaxClimb = 0.45f, AgentMaxSlope = 30f, WalkableArea = 7
        });
        Bake(sweep, "divided-room", new NavTestGeometry().Floor(0, 0, 20, 20).Box(new(0, 0, 9.5f), new(8, 2, 10.5f)).Box(new(12, 0, 9.5f), new(20, 2, 10.5f)), defaults);
        Bake(sweep, "terrain-hill", new NavTestGeometry().Terrain(0, 0, 24, 24, 48, static (x, z) => 1.5f * MathF.Sin(x / 6f) * MathF.Sin(z / 6f)), defaults);
        Bake(sweep, "island", new NavTestGeometry().Floor(0, 0, 20, 20).Floor(40, 0, 41, 41.5f), defaults);
        Bake(sweep, "zipline", new NavTestGeometry().Floor(0, 0, 10, 10).Floor(50, 0, 60, 10), defaults);

        // NavAreaVolumeTests' volumes on its 20 m room, and NavTileCacheTests' on its corridor level.
        var room = new NavTestGeometry().Floor(0, 0, 20, 20);

        Bake(sweep, "volume-water", room, defaults, [NavAreaVolume.Box(new(new(8, -1, 0), new(12, 3, 20)), Water)]);
        Bake(sweep, "volume-water-short", room, defaults, [NavAreaVolume.Box(new(new(8, -1, 0), new(12, 3, 14)), Water)]);
        Bake(sweep, "volume-above", room, defaults, [NavAreaVolume.Box(new(new(8, 5, 0), new(12, 9, 20)), Water)]);
        Bake(sweep, "volume-triangle", room, defaults, [NavAreaVolume.Convex([new(10, 0, 10), new(19, 0, 10), new(19, 0, 19)], -1f, 3f, Water)]);

        // All three kinds on a 10 m floor, small enough to commit: a carving cylinder, then painting.
        Bake(files, "volume-small", new NavTestGeometry().Floor(0, 0, 10, 10), defaults, [
            Cylinder(new(5, 0, 5), 1.5f, 2f, NavArea.Null),
            NavAreaVolume.Box(new(new(1, -1, 1), new(4, 3, 9)), Water),
            NavAreaVolume.Convex([new(6, 0, 6), new(9.5f, 0, 6), new(9.5f, 0, 9.5f)], -1f, 3f, 12)
        ]);

        var corridor = new NavTestGeometry().Floor(0, 0, 30, 30).Box(new(0, 0, 13), new(12, 3, 17)).Box(new(18, 0, 13), new(30, 3, 17));

        Bake(sweep, "volume-obstacles", corridor, defaults, [
            Cylinder(new(15, 0, 15), 2.5f, 2f, NavArea.Null),
            Cylinder(new(8, 0, 8), 2f, 2f, NavArea.Null, 7),
            NavAreaVolume.Box(new(new(2, -1, 2), new(10, 3, 10)), Water)
        ]);

        // One tile of a tiled bake of the pillared room: the field's volume is the tile's grown by the
        // border, so the floor runs past its minimum on both axes and folds into row and column 0.
        var pillars = PillarLevel();
        var pillarBounds = NavMeshBaker.Volume(pillars.Vertices, defaults);

        Bake(files, "pillars-tile-1-1", pillars, defaults, bounds: Tile(pillarBounds, defaults, 32, 1, 1));
        Bake(files, "pillars-tile-0-0", pillars, defaults, bounds: Tile(pillarBounds, defaults, 32, 0, 0));

        Bake(sweep, "pillars", pillars, defaults);
        Bake(sweep, "ring-48", Ring(), defaults);
        Bake(sweep, "asset-level", new NavTestGeometry().Floor(0, 0, 30, 30).Box(new(9, 0, 9), new(12, 2, 21)).Box(new(18, 0, 9), new(21, 2, 21)), defaults);
        Bake(sweep, "corridor", corridor, defaults);
        files["navigation-cache/corridor.txt"] = NavigationBakes.Cache(commit, corridor, defaults);

        foreach (var size in (float[])[40f, 80f]) {
            var (vertices, indices) = BenchmarkLevel.Build(size);

            foreach (var cell in (float[])[0.2f, 0.3f]) {
                var settings = new NavMeshBuildSettings { CellSize = cell, CellHeight = cell / 2, AgentRadius = 0.6f };

                Write(sweep, $"level-{Float(size)}-{Float(cell)}", commit, vertices, indices, NavMeshBaker.Volume(vertices, settings), settings, []);
            }
        }
    }

    /// <summary>An 8 m floor under four bars, from 0.45 m up to 0.48, 0.7, 0.95 and 1.6 m, beside ramps of a slope's degrees less one and more one.</summary>
    static NavTestGeometry CurbRamps(float slope) {
        var geometry = new NavTestGeometry().Floor(0, 0, 8, 8);

        foreach (var (at, top) in (ReadOnlySpan<(float, float)>)[(1f, 0.48f), (2f, 0.7f), (3f, 0.95f), (4f, 1.6f)]) {
            geometry.Wall(new(1, 0.45f, at), new(7, top, at));
        }

        foreach (var (at, degrees) in (ReadOnlySpan<(float, float)>)[(0f, slope - 1f), (4f, slope + 1f)]) {
            var rise = MathF.Tan(degrees * MathF.PI / 180f);

            geometry.Terrain(8, at, 11, at + 4, 4, (x, _) => (x - 8f) * rise);
        }

        return geometry;
    }

    /// <summary><c>WatershedTests.Level</c>: a 40 m floor with sixteen 1.5 × 3 m pillars.</summary>
    static NavTestGeometry PillarLevel() {
        var geometry = new NavTestGeometry().Floor(0, 0, 40, 40);

        for (var z = 8f; z < 36f; z += 8f) {
            for (var x = 8f; x < 36f; x += 8f) {
                geometry.Box(new(x - 0.75f, 0, z - 0.75f), new(x + 0.75f, 3, z + 0.75f));
            }
        }

        return geometry;
    }

    /// <summary><c>WatershedTests.WatershedFollowsAShapeTheSweepCannot</c>'s ring of 48 blocks.</summary>
    static NavTestGeometry Ring() {
        var geometry = new NavTestGeometry().Floor(0, 0, 40, 40);

        for (var angle = 0; angle < 48; angle++) {
            var radians = angle / 48f * MathF.Tau;
            var x = 20f + 10f * MathF.Cos(radians);
            var z = 20f + 10f * MathF.Sin(radians);

            geometry.Box(new(x - 0.7f, 0, z - 0.7f), new(x + 0.7f, 3, z + 0.7f));
        }

        return geometry;
    }

    /// <summary>The voxel volume of tile (x, z) of <c>NavMeshBaker.BakeTiles</c>: the tile, grown by the border.</summary>
    static BoundingBox Tile(BoundingBox bounds, NavMeshBuildSettings settings, int tileSize, int x, int z) {
        var extent = tileSize * settings.CellSize;
        var margin = (settings.WalkableRadiusInCells + 3) * settings.CellSize;
        var minimum = new Vector3(bounds.Minimum.X + x * extent, bounds.Minimum.Y, bounds.Minimum.Z + z * extent);

        return new(
            new(minimum.X - margin, minimum.Y, minimum.Z - margin),
            new(minimum.X + extent + margin, bounds.Maximum.Y, minimum.Z + extent + margin)
        );
    }

    static void Write(SortedDictionary<string, string> into, string name, string commit, Vector3[] vertices, int[] indices, BoundingBox bounds, NavMeshBuildSettings settings, NavAreaVolume[] volumes) {
        var text = new StringBuilder();

        text.Append(Text.Header(commit));
        Line(text, "settings", Float(settings.CellSize), Float(settings.CellHeight), Float(settings.AgentHeight), Float(settings.AgentRadius), Float(settings.AgentMaxClimb), Float(settings.AgentMaxSlope), Int(settings.WalkableArea));
        Line(text, "derived", Int(settings.WalkableHeightInCells), Int(settings.WalkableClimbInCells), Int(settings.WalkableRadiusInCells));
        Line(text, "bounds", Float(bounds.Minimum.X), Float(bounds.Minimum.Y), Float(bounds.Minimum.Z), Float(bounds.Maximum.X), Float(bounds.Maximum.Y), Float(bounds.Maximum.Z));

        foreach (var vertex in vertices) {
            Line(text, "position", Float(vertex.X), Float(vertex.Y), Float(vertex.Z));
        }

        for (var at = 0; at < indices.Length; at += 3) {
            Line(text, "triangle", Int(indices[at]), Int(indices[at + 1]), Int(indices[at + 2]));
        }

        foreach (var volume in volumes) {
            if (Cylinders.TryGetValue(volume, out var cylinder)) {
                Line(text, "cylinder", Float(cylinder.Centre.X), Float(cylinder.Centre.Y), Float(cylinder.Centre.Z), Float(cylinder.Radius), Float(cylinder.Height), Int(cylinder.Segments));
            }

            var footprint = new List<string> { Cylinders.TryGetValue(volume, out _) ? "cylinder" : volume.Shape.Length == 4 ? "box" : "convex", Int(volume.Area), Float(volume.MinimumY), Float(volume.MaximumY) };

            foreach (var point in volume.Shape) {
                footprint.AddRange([Float(point.X), Float(point.Y), Float(point.Z)]);
            }

            Line(text, "volume", [..footprint]);
        }

        // The stages, as NavMeshBaker.BuildSurface and BuildTile run them.
        var areas = new byte[indices.Length / 3];
        var mark = HeightfieldType.GetMethod("MarkWalkableTriangles")!.CreateDelegate<MarkWalkable>();

        mark(settings.AgentMaxSlope, vertices, indices, areas, settings.WalkableArea);
        Line(text, "areas", [..areas.Select(static area => Int(area))]);

        var field = Activator.CreateInstance(HeightfieldType, bounds, settings.CellSize, settings.CellHeight)!;
        var rasterize = HeightfieldType.GetMethod("RasterizeTriangles")!.CreateDelegate<Rasterize>(field);

        rasterize(vertices, indices, areas, settings.WalkableClimbInCells);
        Heightfield(text, "rasterized", field, true);
        Call(field, "FilterLowHangingWalkableObstacles", settings.WalkableClimbInCells);
        Heightfield(text, "low-hanging", field, false);
        Call(field, "FilterLedgeSpans", settings.WalkableHeightInCells, settings.WalkableClimbInCells);
        Heightfield(text, "ledges", field, false);
        Call(field, "FilterWalkableLowHeightSpans", settings.WalkableHeightInCells);
        Heightfield(text, "low-height", field, false);

        var compact = CompactType.GetMethod("Build")!.Invoke(null, [field, settings.WalkableHeightInCells, settings.WalkableClimbInCells])!;

        Compact(text, "built", compact, true);

        foreach (var volume in volumes.Where(static volume => volume.Area == NavArea.Null)) {
            Call(compact, "MarkArea", volume);
        }

        Compact(text, "carved", compact, false);
        Call(compact, "ErodeWalkableArea", settings.WalkableRadiusInCells);
        Compact(text, "eroded", compact, false);

        foreach (var volume in volumes.Where(static volume => volume.Area != NavArea.Null)) {
            Call(compact, "MarkArea", volume);
        }

        Compact(text, "painted", compact, false);
        Call(compact, "BuildDistanceField");
        Line(text, "distances", [..((ushort[])Get(compact, "Distances")).Select(static value => Int(value))]);
        Line(text, "maximum-distance", Int((ushort)Get(compact, "MaximumDistance")));
        into[$"navigation/{name}.txt"] = text.ToString();
        into[$"navigation-regions/{name}.txt"] = Regions(commit, compact);
        into[$"navigation-polys/{name}.txt"] = Polys(commit, compact, settings);
        into[$"navigation-detail/{name}.txt"] = Detail(commit, compact, settings);
        into[$"navigation-bake/{name}.txt"] = NavigationBakes.Bakes(commit, vertices, indices, bounds, settings, volumes);
    }

    /// <summary>The field's outlines and polygons, its areas put back between two partitions.</summary>
    static string Polys(string commit, object compact, NavMeshBuildSettings settings) {
        var text = new StringBuilder();
        var areas = (byte[])Get(compact, "Areas");
        var painted = (byte[])areas.Clone();
        var outline = Assembly.GetType("Vixen.Navigation.Baking.ContourSet", true)!.GetMethod("Build")!;
        var polygons = Assembly.GetType("Vixen.Navigation.Baking.PolyMesh", true)!.GetMethod("Build")!;

        text.Append(Text.Header(commit));

        foreach (var partitioning in (string[])["Watershed", "Monotone"]) {
            foreach (var (edge, corners) in ((float, int)[])[(settings.MaxEdgeLength / settings.CellSize, 6), (0f, 3)]) {
                painted.CopyTo(areas, 0);
                Call(compact, "BuildRegions" + partitioning, settings.MinRegionArea, settings.MergeRegionArea);

                var contours = outline.Invoke(null, [compact, settings.MaxSimplificationError, edge])!;
                var mesh = polygons.Invoke(null, [contours, corners])!;

                Line(text, "case", partitioning, Float(settings.MaxSimplificationError), Float(edge), Int(corners));

                foreach (var contour in (System.Collections.IEnumerable)Get(contours, "Contours")) {
                    Line(text, "contour", [Int((ushort)Get(contour, "Region")), Int((byte)Get(contour, "Area")), ..((int[])Get(contour, "Vertices")).Select(static value => Int(value))]);
                }

                Line(text, "vertices", [..((List<int>)Get(mesh, "Vertices")).Select(static value => Int(value))]);
                Line(text, "polys", [..((List<int>)Get(mesh, "Polys")).Select(static value => Int(value))]);
                Line(text, "neighbors", [..((List<int>)Get(mesh, "Neighbours")).Select(static value => Int(value))]);
                Line(text, "ids", [..((List<ushort>)Get(mesh, "Regions")).Select(static value => Int(value))]);
                Line(text, "areas", [..((List<byte>)Get(mesh, "Areas")).Select(static value => Int(value))]);
            }
        }

        painted.CopyTo(areas, 0);

        return text.ToString();
    }

    /// <summary>The field's partition at every setting, its areas put back between two.</summary>
    static string Regions(string commit, object compact) {
        var text = new StringBuilder();
        var areas = (byte[])Get(compact, "Areas");
        var painted = (byte[])areas.Clone();

        text.Append(Text.Header(commit));

        foreach (var partitioning in (string[])["Watershed", "Monotone"]) {
            foreach (var minimum in (int[])[0, 8]) {
                foreach (var merge in (int[])[0, 20, 4000]) {
                    painted.CopyTo(areas, 0);
                    Call(compact, "BuildRegions" + partitioning, minimum, merge);
                    Line(text, "regions", partitioning, Int(minimum), Int(merge), Int((int)Get(compact, "RegionCount")));
                    Line(text, "ids", Runs(((Array)Get(compact, "Spans")).Cast<object>().Select(static span => (int)(ushort)Field(span, "Region"))));
                    Line(text, "areas", Runs(areas.Select(static area => (int)area)));
                }
            }
        }

        painted.CopyTo(areas, 0);

        return text.ToString();
    }

    /// <summary>The heights inside the polygons of each partition, at three spacings.</summary>
    static string Detail(string commit, object compact, NavMeshBuildSettings settings) {
        var text = new StringBuilder();
        var areas = (byte[])Get(compact, "Areas");
        var painted = (byte[])areas.Clone();
        var outline = Assembly.GetType("Vixen.Navigation.Baking.ContourSet", true)!.GetMethod("Build")!;
        var polygons = Assembly.GetType("Vixen.Navigation.Baking.PolyMesh", true)!.GetMethod("Build")!;
        var sample = Assembly.GetType("Vixen.Navigation.Baking.PolyMeshDetail", true)!.GetMethod("Build")!;

        text.Append(Text.Header(commit));

        foreach (var partitioning in (string[])["Watershed", "Monotone"]) {
            painted.CopyTo(areas, 0);
            Call(compact, "BuildRegions" + partitioning, settings.MinRegionArea, settings.MergeRegionArea);

            var contours = outline.Invoke(null, [compact, settings.MaxSimplificationError, settings.MaxEdgeLength / settings.CellSize])!;
            var mesh = polygons.Invoke(null, [contours, settings.MaxVerticesPerPoly])!;

            foreach (var spacing in (float[])[0.9f, 1.8f, 3.6f]) {
                var distance = spacing / settings.CellSize;
                var error = settings.DetailSampleMaxError / settings.CellHeight * 16;
                var detail = sample.Invoke(null, [mesh, compact, distance, error, settings.WalkableHeightInCells])!;

                Line(text, "detail", partitioning, Float(distance), Float(error));
                Line(text, "vertices", [..((List<Vector3>)Get(detail, "Vertices")).SelectMany(static vertex => (string[])[Float(vertex.X), Float(vertex.Y), Float(vertex.Z)])]);
                Line(text, "triangles", [..((List<int>)Get(detail, "Triangles")).Select(static value => Int(value))]);
                Line(text, "polys", [..((System.Collections.IEnumerable)Get(detail, "Polys")).Cast<object>().SelectMany(static poly => (string[])[Int((int)Get(poly, "FirstVertex")), Int((int)Get(poly, "VertexCount")), Int((int)Get(poly, "FirstTriangle")), Int((int)Get(poly, "TriangleCount"))])]);
            }
        }

        painted.CopyTo(areas, 0);

        return text.ToString();
    }

    static string[] Runs(IEnumerable<int> values) {
        var runs = new List<(int Value, int Length)>();

        foreach (var value in values) {
            if (runs.Count > 0 && runs[^1].Value == value) {
                runs[^1] = (value, runs[^1].Length + 1);
            } else {
                runs.Add((value, 1));
            }
        }

        return [..runs.SelectMany(static run => (string[])[Int(run.Value), Int(run.Length)])];
    }

    static void Heightfield(StringBuilder text, string stage, object field, bool whole) {
        var width = (int)Get(field, "Width");
        var depth = (int)Get(field, "Depth");
        var first = HeightfieldType.GetMethod("First")!;
        var span = HeightfieldType.GetMethod("Span")!;
        var counts = new List<string>();
        var spans = new List<string>();
        var areas = new List<string>();

        Line(text, "heightfield", stage, Int(width), Int(depth));

        for (var z = 0; z < depth; z++) {
            for (var x = 0; x < width; x++) {
                var count = 0;

                for (var index = (int)first.Invoke(field, [x, z])!; index >= 0;) {
                    var value = span.Invoke(field, [index])!;

                    spans.AddRange([Int((ushort)Field(value, "Min")), Int((ushort)Field(value, "Max")), Int((byte)Field(value, "Drop"))]);
                    areas.Add(Int((byte)Field(value, "Area")));
                    count++;
                    index = (int)Field(value, "Next");
                }

                counts.Add(Int(count));
            }
        }

        if (whole) {
            Line(text, "counts", [..counts]);
            Line(text, "spans", [..spans]);
        }

        Line(text, "areas", [..areas]);
    }

    static void Compact(StringBuilder text, string stage, object compact, bool whole) {
        Line(text, "compact", stage);

        if (whole) {
            var cells = new List<string>();
            var spans = new List<string>();

            foreach (var cell in (Array)Get(compact, "Cells")) {
                cells.AddRange([Int((int)Field(cell, "Index")), Int((int)Field(cell, "Count"))]);
            }

            foreach (var span in (Array)Get(compact, "Spans")) {
                spans.AddRange([Int((ushort)Field(span, "Y")), Int((byte)Field(span, "Drop")), Int((byte)Field(span, "Height")), Int((long)(uint)Field(span, "Connections"))]);
            }

            Line(text, "cells", [..cells]);
            Line(text, "spans", [..spans]);
        }

        Line(text, "areas", [..((byte[])Get(compact, "Areas")).Select(static area => Int(area))]);
    }

    // What a cylinder was made from, so the Sable factory can be checked against its footprint.
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<NavAreaVolume, CylinderOf> Cylinders = [];

    sealed record CylinderOf(Vector3 Centre, float Radius, float Height, int Segments);

    static NavAreaVolume Cylinder(Vector3 centre, float radius, float height, byte area, int segments = 12) {
        var volume = NavAreaVolume.Cylinder(centre, radius, height, area, segments);

        Cylinders.Add(volume, new(centre, radius, height, segments));

        return volume;
    }

    static object Get(object owner, string name) => owner.GetType().GetProperty(name)!.GetValue(owner)!;

    static object Field(object owner, string name) => owner.GetType().GetField(name)!.GetValue(owner)!;

    static void Call(object owner, string name, params object[] arguments) => owner.GetType().GetMethod(name)!.Invoke(owner, arguments);
}
