// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Navigation;
using Vixen.Navigation.Baking;
using BenchmarkLevel = Vixen.Benchmarks.Navigation.Level;

namespace Geometry.BenchVixen;

/// <summary>
///     The navmesh bake (#50) on the level of Vixen's own <c>BakeBenchmarks</c>: whole, tiled, and in a tile
///     cache a crate is put down in and picked up from, whose rebuilt tiles Vixen also links into its mesh.
///     <c>benches/NavMeshBakerBench.sb</c> is its Sable side.
/// </summary>
[Config(typeof(InProcessConfig))]
public class NavMeshBakerBench {
    readonly Dictionary<string, (Vector3[] Vertices, int[] Indices, BoundingBox Bounds, NavMeshBuildSettings Settings)> inputs = new();
    readonly Dictionary<string, (NavTileCache Cache, NavMesh Mesh)> caches = new();

    [GlobalSetup]
    public void Setup() {
        foreach (var size in (int[])[40, 80]) {
            var (vertices, indices) = BenchmarkLevel.Build(size);

            foreach (var (name, cell) in ((string, float)[])[("0.2", 0.2f), ("0.3", 0.3f)]) {
                foreach (var partitioning in (NavMeshPartitioning[])[NavMeshPartitioning.Watershed, NavMeshPartitioning.Monotone]) {
                    var settings = new NavMeshBuildSettings { CellSize = cell, CellHeight = cell * 0.5f, AgentRadius = 0.6f, Partitioning = partitioning };

                    inputs[$"{size}-{name}-{partitioning.ToString().ToLowerInvariant()}"] = (vertices, indices, NavMeshBaker.Volume(vertices, settings), settings);
                }
            }

            var cached = inputs[$"{size}-0.3-monotone"];
            var cache = NavTileCache.Build(cached.Vertices, cached.Indices, cached.Bounds, cached.Settings);

            caches[$"{size}-0.3-monotone"] = (cache, cache.CreateNavMesh());
        }
    }

    [Benchmark]
    [Arguments("40-0.2-watershed")]
    [Arguments("40-0.2-monotone")]
    [Arguments("40-0.3-watershed")]
    [Arguments("40-0.3-monotone")]
    [Arguments("80-0.2-watershed")]
    [Arguments("80-0.2-monotone")]
    [Arguments("80-0.3-watershed")]
    [Arguments("80-0.3-monotone")]
    public int WholeLevel(string input) => NavMeshBaker.Bake(inputs[input].Vertices, inputs[input].Indices, inputs[input].Bounds, inputs[input].Settings)!.Polys.Length;

    [Benchmark]
    [Arguments("40-0.2-watershed")]
    [Arguments("40-0.2-monotone")]
    [Arguments("40-0.3-watershed")]
    [Arguments("40-0.3-monotone")]
    [Arguments("80-0.2-watershed")]
    [Arguments("80-0.2-monotone")]
    [Arguments("80-0.3-watershed")]
    [Arguments("80-0.3-monotone")]
    public int TiledLevel(string input) => NavMeshBaker.BakeTiles(inputs[input].Vertices, inputs[input].Indices, inputs[input].Bounds, inputs[input].Settings).Tiles.Count;

    [Benchmark]
    [Arguments("40-0.3-monotone")]
    [Arguments("80-0.3-monotone")]
    public int CachedLevel(string input) => NavTileCache.Build(inputs[input].Vertices, inputs[input].Indices, inputs[input].Bounds, inputs[input].Settings).Columns;

    [Benchmark]
    [Arguments("40-0.3-monotone")]
    [Arguments("80-0.3-monotone")]
    public int CrateDownAndUp(string input) {
        var (cache, mesh) = caches[input];
        var handle = cache.AddObstacle(NavAreaVolume.Cylinder(new(20, 0, 20), 1f, 2f, NavArea.Null));
        var down = cache.Update(mesh, 100);

        cache.RemoveObstacle(handle);

        return down + cache.Update(mesh, 100);
    }
}
