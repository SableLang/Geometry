// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Rendering.VirtualGeometry;

namespace Geometry.Oracle;

/// <summary>
///     The partitioner's oracle (#55): Vixen's <c>Topology.BuildTriangleGraph</c> and
///     <c>FromPairs</c>, and <c>GraphPartitioner.Partition</c> of what they built, written to
///     <c>clusters/{name}.txt</c>. Both are internal to VirtualGeometry, so <c>GraphPartitioner.cs</c>
///     is compiled here as <c>Topology.cs</c> is (<c>Oracle.csproj</c>).
/// </summary>
/// <remarks>
///     A file of its own format, one record per line. A mesh case: <c>position x y z</c> per vertex,
///     <c>corners ...</c>, and <c>welded ...</c> (what <c>Topology.Weld</c> gave). Every case: the graph
///     Vixen built as <c>offsets ...</c>, <c>neighbours ...</c> and <c>weights ...</c>, then
///     <c>partition K p0 p1 ...</c>, one part per node, for each part count K. A graph case has no
///     mesh records: its graph was built by <c>FromPairs</c> from the pairs its rows hold (each
///     neighbour above its node, with its weight). Floats as <c>float.ToString("R")</c>.
/// </remarks>
static class Clusters {
    static readonly int[] PartCounts = [2, 3, 5, 7, 8, 13, 16, 40];

    public static void Export(string commit, SortedDictionary<string, string> files) {
        var sphere = Shapes.Sphere(3);

        files["clusters/grid-8.txt"] = MeshCase(commit, Shapes.Grid(8));
        files["clusters/grid-16.txt"] = MeshCase(commit, Shapes.Grid(16));
        files["clusters/sphere-2.txt"] = MeshCase(commit, Shapes.Sphere(2));
        files["clusters/sphere-3.txt"] = MeshCase(commit, sphere);
        files["clusters/sphere-2-soup.txt"] = MeshCase(commit, Soup(Shapes.Sphere(2)));
        files["clusters/fold.txt"] = MeshCase(commit, Fold());
        files["clusters/grid-4.txt"] = MeshCase(commit, Shapes.Grid(4));
        files["clusters/split-pair.txt"] = MeshCase(commit, SplitPair());

        files["clusters/lattice-16.txt"] = GraphCase(commit, Lattice(16));
        files["clusters/lattice-20.txt"] = GraphCase(commit, Lattice(20));
        files["clusters/lattice-24.txt"] = GraphCase(commit, Lattice(24));
        files["clusters/two-squares.txt"] = GraphCase(commit, Topology.FromPairs(8, Pairs([(0, 1), (1, 2), (2, 3), (3, 0), (4, 5), (5, 6), (6, 7), (7, 4)])));
        files["clusters/path-5.txt"] = GraphCase(commit, Topology.FromPairs(5, Pairs([(0, 1), (1, 2), (2, 3), (3, 4)])));
        files["clusters/no-edges-6.txt"] = GraphCase(commit, Topology.FromPairs(6, []));
        files["clusters/sphere-3-clusters.txt"] = GraphCase(commit, ClusterGraph(sphere, 40));
    }

    static string MeshCase(string commit, MeshletBuildInput mesh) {
        var welded = Topology.Weld(mesh.Positions);
        var text = Header(commit);

        foreach (var position in mesh.Positions) {
            text.Append("position ").Append(Float(position.X)).Append(' ').Append(Float(position.Y)).Append(' ').Append(Float(position.Z)).Append('\n');
        }

        Line(text, "corners", mesh.Indices);
        Line(text, "welded", welded);
        Rows(text, Topology.BuildTriangleGraph(mesh.Indices, welded));

        return text.ToString();
    }

    static string GraphCase(string commit, Graph graph) {
        var text = Header(commit);

        Rows(text, graph);

        return text.ToString();
    }

    static StringBuilder Header(string commit) =>
        new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

    static void Rows(StringBuilder text, Graph graph) {
        Line(text, "offsets", graph.Offsets);
        Line(text, "neighbours", graph.Neighbours);
        Line(text, "weights", graph.Weights);

        foreach (var count in PartCounts) {
            text.Append("partition ").Append(Int(count));

            foreach (var part in GraphPartitioner.Partition(graph, count)) {
                text.Append(' ').Append(Int(part));
            }

            text.Append('\n');
        }
    }

    /// <summary>Every triangle with three vertices of its own, so the graph is all the weld's.</summary>
    static MeshletBuildInput Soup(MeshletBuildInput mesh) =>
        new() { Positions = [..mesh.Indices.Select(corner => mesh.Positions[corner])], Indices = [..Enumerable.Range(0, mesh.Indices.Length)] };

    /// <summary>
    ///     A quad, a degenerate triangle over two of its corners (a pair weighing 2), a copy of the first
    ///     triangle wound back over a split vertex (weighing 3), and a fin of three triangles on one edge.
    /// </summary>
    static MeshletBuildInput Fold() => new() {
        Positions = [new(0, 0, 0), new(1, 0, 0), new(0, 1, 0), new(1, 1, 0), new(1, 0, 0), new(0, 0, 1), new(0, 0, -1)],
        Indices = [0, 1, 2, 2, 1, 3, 2, 1, 2, 0, 2, 4, 0, 1, 5, 1, 0, 6]
    };

    /// <summary>
    ///     <c>TopologyTests.TwoTrianglesSharingAnEdgeAreNeighboursEvenWhenTheirVerticesAreSplit</c>' pair, line
    ///     for line (#58): two triangles over one edge whose vertices are split, so they share no index.
    /// </summary>
    static MeshletBuildInput SplitPair() => new() {
        Positions = [new(0, 0, 0), new(1, 0, 0), new(0, 0, 1), new(1, 0, 0), new(0, 0, 1), new(1, 0, 1)],
        Indices = [0, 1, 2, 3, 5, 4]
    };

    /// <summary>The square lattice of <c>GraphPartitionerTests.Grid</c>, line for line.</summary>
    static Graph Lattice(int side) {
        var pairs = new Dictionary<long, int>();

        for (var y = 0; y < side; y++) {
            for (var x = 0; x < side; x++) {
                var node = y * side + x;

                if (x + 1 < side) {
                    pairs[Topology.Edge(node, node + 1)] = 1;
                }

                if (y + 1 < side) {
                    pairs[Topology.Edge(node, node + side)] = 1;
                }
            }
        }

        return Topology.FromPairs(side * side, pairs);
    }

    static Dictionary<long, int> Pairs((int A, int B)[] edges) {
        var pairs = new Dictionary<long, int>();

        foreach (var (a, b) in edges) {
            pairs[Topology.Edge(a, b)] = 1;
        }

        return pairs;
    }

    /// <summary>
    ///     A mesh cut into clusters, and the graph of those clusters weighted by how many triangle
    ///     adjacencies cross between each pair: the shape of graph the build's grouping cuts, with
    ///     weights above 1.
    /// </summary>
    static Graph ClusterGraph(MeshletBuildInput mesh, int clusters) {
        var triangles = Topology.BuildTriangleGraph(mesh.Indices, Topology.Weld(mesh.Positions));
        var parts = GraphPartitioner.Partition(triangles, clusters);
        var pairs = new Dictionary<long, int>();

        for (var node = 0; node < triangles.NodeCount; node++) {
            for (var edge = triangles.Offsets[node]; edge < triangles.Offsets[node + 1]; edge++) {
                var neighbour = triangles.Neighbours[edge];

                if (neighbour > node && parts[node] != parts[neighbour]) {
                    var key = Topology.Edge(parts[node], parts[neighbour]);

                    pairs[key] = pairs.GetValueOrDefault(key) + triangles.Weights[edge];
                }
            }
        }

        return Topology.FromPairs(clusters, pairs);
    }

    static void Line(StringBuilder text, string keyword, ReadOnlySpan<int> values) {
        text.Append(keyword);

        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }

        text.Append('\n');
    }

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
