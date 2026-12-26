// SPDX-License-Identifier: Apache-2.0

using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Navigation;
using Vixen.Navigation.Baking;
using Vixen.Navigation.Tests;

namespace Geometry.Oracle;

/// <summary>
///     Vixen's whole navmesh bakes (#50), for <c>NavBakeOracle</c>: <c>navigation-bake/{name}.txt</c>, a
///     fixture's bake as one tile and as tiles of 32, 48 and 64 cells, under both partitionings; and
///     <c>navigation-cache/corridor.txt</c>, obstacles coming and going in a <c>NavTileCache</c>.
/// </summary>
/// <remarks>
///     <c>bake PARTITIONING TILESIZE</c>, 0 for one tile, then <c>params</c> (origin, tile width and depth,
///     the two tolerances), and per tile <c>tile X Z</c>, <c>vertices</c>, <c>polys</c> (first vertex, count,
///     area, flags), <c>corners</c>, <c>neighbors</c>, <c>detail</c> (first vertex, count, first triangle,
///     count), <c>detail-vertices</c> and <c>detail-triangles</c>. The cache's file goes on with steps:
///     <c>add AREA MINY MAXY x y z ...</c> or <c>remove SLOT</c>, <c>pending N</c>, and then the tiles as each
///     is rebuilt, <c>gone X Z</c> for one with nothing left, and no record for one that had nothing before. Its partitioning is the row sweep only: under
///     the watershed Vixen's cache goes on with stale distances (#4).
/// </remarks>
static class NavigationBakes {
    public static string Bakes(string commit, Vector3[] vertices, int[] indices, BoundingBox bounds, NavMeshBuildSettings settings, NavAreaVolume[] volumes) {
        var text = Start(commit);

        foreach (var partitioning in (NavMeshPartitioning[])[NavMeshPartitioning.Watershed, NavMeshPartitioning.Monotone]) {
            var asked = settings with { Partitioning = partitioning };

            Navigation.Line(text, "bake", partitioning.ToString(), "0");

            if (NavMeshBaker.Bake(vertices, indices, bounds, asked, volumes) is { } whole) {
                Tile(text, whole);
            }

            foreach (var size in (int[])[32, 48, 64]) {
                var result = NavMeshBaker.BakeTiles(vertices, indices, bounds, asked, size, volumes);

                Navigation.Line(text, "bake", partitioning.ToString(), Navigation.Int(size));
                Params(text, result.Params);

                foreach (var tile in result.Tiles) {
                    Tile(text, tile);
                }
            }
        }

        return text.ToString();
    }

    public static string Cache(string commit, NavTestGeometry geometry, NavMeshBuildSettings settings) {
        var asked = settings with { Partitioning = NavMeshPartitioning.Monotone };
        var text = Start(commit);
        var cache = NavTileCache.Build(geometry.Vertices, geometry.Indices, NavMeshBaker.Volume(geometry.Vertices, asked), asked, 32);
        var mesh = cache.CreateNavMesh();
        var handles = new List<NavObstacleHandle>();

        Navigation.Line(text, "bake", "Monotone", "32");
        Params(text, cache.Params);

        for (var z = 0; z < cache.Rows; z++) {
            for (var x = 0; x < cache.Columns; x++) {
                if (mesh.TileAt(x, z) is { } tile) {
                    Tile(text, tile.Data);
                }
            }
        }

        void Drain() {
            Navigation.Line(text, "pending", Navigation.Int(cache.PendingTiles));

            while (cache.PendingTiles > 0) {
                var before = new Dictionary<(int, int), NavMeshTileData?>();

                for (var z = 0; z < cache.Rows; z++) {
                    for (var x = 0; x < cache.Columns; x++) {
                        before[(x, z)] = mesh.TileAt(x, z)?.Data;
                    }
                }

                cache.Update(mesh);

                foreach (var ((x, z), data) in before) {
                    var now = mesh.TileAt(x, z)?.Data;

                    if (ReferenceEquals(now, data)) {
                        continue;
                    }

                    if (now is null) {
                        Navigation.Line(text, "gone", Navigation.Int(x), Navigation.Int(z));
                    } else {
                        Tile(text, now);
                    }
                }
            }
        }

        void Add(NavAreaVolume volume) {
            handles.Add(cache.AddObstacle(volume));
            Navigation.Line(text, "add", [Navigation.Int(volume.Area), Navigation.Float(volume.MinimumY), Navigation.Float(volume.MaximumY), ..volume.Shape.ToArray().SelectMany(static point => Three(point))]);
            Drain();
        }

        void Remove(int at) {
            cache.RemoveObstacle(handles[at]);
            Navigation.Line(text, "remove", Navigation.Int(handles[at].Index));
            Drain();
        }

        Add(NavAreaVolume.Cylinder(new(15, 0, 15), 2.5f, 2f, NavArea.Null));
        Add(NavAreaVolume.Box(new(new(2, -1, 2), new(10, 3, 10)), 8));
        Remove(0);
        // Over a whole tile: nothing of it is left. It takes the free slot, before the water's.
        Add(NavAreaVolume.Box(new(new(-1, -1, -1), new(12, 3, 12)), NavArea.Null));
        Remove(1);
        Remove(2);

        return text.ToString();
    }

    static StringBuilder Start(string commit) =>
        new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

    static void Params(StringBuilder text, NavMeshParams grid) =>
        Navigation.Line(text, "params", [..Three(grid.Origin), Navigation.Float(grid.TileWidth), Navigation.Float(grid.TileDepth), Navigation.Float(grid.BorderTolerance), Navigation.Float(grid.ClimbTolerance)]);

    static void Tile(StringBuilder text, NavMeshTileData tile) {
        Navigation.Line(text, "tile", Navigation.Int(tile.X), Navigation.Int(tile.Z));
        Navigation.Line(text, "vertices", [..tile.Vertices.SelectMany(static vertex => Three(vertex))]);
        Navigation.Line(text, "polys", [..tile.Polys.SelectMany(static poly => (string[])[Navigation.Int(poly.FirstVertex), Navigation.Int(poly.VertexCount), Navigation.Int(poly.Area), Navigation.Int((long)poly.Flags)])]);
        Navigation.Line(text, "corners", [..tile.PolyVertices.Select(static value => Navigation.Int(value))]);
        Navigation.Line(text, "neighbors", [..tile.PolyNeighbours.Select(static value => Navigation.Int(value))]);
        Navigation.Line(text, "detail", [..tile.Detail.SelectMany(static poly => (string[])[Navigation.Int(poly.FirstVertex), Navigation.Int(poly.VertexCount), Navigation.Int(poly.FirstTriangle), Navigation.Int(poly.TriangleCount)])]);
        Navigation.Line(text, "detail-vertices", [..tile.DetailVertices.SelectMany(static vertex => Three(vertex))]);
        Navigation.Line(text, "detail-triangles", [..tile.DetailTriangles.Select(static value => Navigation.Int(value))]);
    }

    static string[] Three(Vector3 point) => [Navigation.Float(point.X), Navigation.Float(point.Y), Navigation.Float(point.Z)];
}
