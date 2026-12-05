// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Rendering.VirtualGeometry;

namespace Geometry.Oracle;

/// <summary>
///     The CPU cut's oracle (#57): Vixen's <c>MeshletCut.SelectByError</c>, both overloads, and its pixel
///     projection, on the DAGs of <c>ClusterDag.cs</c>, written to <c>cluster-cut/{name}.txt</c>.
/// </summary>
/// <remarks>
///     <para>
///         A file of its own format, one record per line. The DAG, as much of it as a cut reads:
///         <c>meshlet error parentError level</c> per cluster and <c>group error | parents...</c> per group,
///         then <c>roots ...</c>. Then <c>cut threshold | clusters...</c> at the 21 thresholds of
///         <c>MeshletCutTests.cs:156</c> (<c>largest group error × step / 20 × 1.5</c>), at 0 and at
///         <c>float.MaxValue</c>; and <c>resident kind k threshold | clusters...</c> for the residency
///         overload, its pages one per cluster (page <c>i</c> holds cluster <c>i</c>), so that a predicate
///         over pages is one over clusters: <c>all</c> at each of the 21 thresholds, <c>roots</c>,
///         <c>none</c>, <c>missing</c> (the first level-0 cluster absent) at 0 and at the largest group
///         error, and <c>level k</c> (resident when the level is at least k) at 0 for every k. And
///         <c>budget triangles | clusters...</c>: <c>SelectByBudget</c> at 1, 100, 800 and 4096 triangles (#58).
///     </para>
///     <para>
///         And, once, in <c>cluster-cut/pixels.txt</c>: <c>pixel error distance fov height result</c> and
///         <c>error pixels distance fov height result</c> over a grid of inputs. Floats as
///         <c>float.ToString("R")</c>, infinities spelled <c>Infinity</c>.
///     </para>
/// </remarks>
static class ClusterCut {
    public static void Export(string commit, SortedDictionary<string, string> files) {
        files["cluster-cut/sphere-3.txt"] = Case(commit, Shapes.Sphere(3), new() { Parallel = false });
        files["cluster-cut/sphere-4.txt"] = Case(commit, Shapes.Sphere(4), new() { Parallel = false });
        files["cluster-cut/grid-24.txt"] = Case(commit, Shapes.Grid(24), new() { Parallel = false });
        files["cluster-cut/strip.txt"] = Case(commit, ClusterDag.Strip(), new() { MaxTriangles = 4, GroupSize = 2, Parallel = false });
        files["cluster-cut/cylinder.txt"] = Case(commit, ClusterDag.Cylinder(16, 8), new() { MaxTriangles = 16, GroupSize = 4, FallbackTriangles = 100, Parallel = false });
        files["cluster-cut/sphere-2.txt"] = Case(commit, Shapes.Sphere(2), new() { Parallel = false });
        files["cluster-cut/grid-8.txt"] = Case(commit, Shapes.Grid(8), new() { Parallel = false });
        files["cluster-cut/grid-16-skinned.txt"] = Case(commit, ClusterDag.Skinned(Shapes.Grid(16)), new() { Parallel = false });
        files["cluster-cut/strip-default.txt"] = Case(commit, ClusterDag.Strip(), new() { Parallel = false });
        files["cluster-cut/pixels.txt"] = Pixels(commit);
    }

    static string Case(string commit, MeshletBuildInput input, MeshletBuildSettings settings) {
        var mesh = MeshletBuilder.Build(input, settings);
        var text = Header(commit);

        foreach (var meshlet in mesh.Meshlets) {
            text.Append("meshlet ").Append(Float(meshlet.Error)).Append(' ').Append(Float(meshlet.ParentError)).Append(' ')
                .Append(Int(meshlet.Level)).Append('\n');
        }

        foreach (var group in mesh.Groups) {
            text.Append("group ").Append(Float(group.Error)).Append(" |");
            Values(text, group.Parents);
            text.Append('\n');
        }

        text.Append("roots");
        Values(text, mesh.Roots);
        text.Append('\n');

        // One page per cluster, page i holding cluster i.
        var pages = new MeshletPageSet { Clusters = [..Enumerable.Range(0, mesh.Meshlets.Length).Select(static index => new MeshletPageCluster { Page = index })] };
        var largest = mesh.Groups.Length == 0 ? 1f : mesh.Groups.Max(static group => group.Error);
        var thresholds = new List<float>();

        for (var step = 0; step <= 20; step++) {
            thresholds.Add(largest * step / 20 * 1.5f);
        }

        foreach (var threshold in thresholds.Append(0f).Append(float.MaxValue)) {
            text.Append("cut ").Append(Float(threshold)).Append(" |");
            Values(text, MeshletCut.SelectByError(mesh, threshold));
            text.Append('\n');
        }

        // The budgeted cut of the fallback (#58): at 1, 100, 800 and 4096 triangles.
        foreach (var budget in (int[])[1, 100, 800, 4096]) {
            text.Append("budget ").Append(Int(budget)).Append(" |");
            Values(text, MeshletCut.SelectByBudget(mesh, budget));
            text.Append('\n');
        }

        foreach (var threshold in thresholds) {
            Resident(text, mesh, pages, "all", 0, threshold, static _ => true);
        }

        var roots = new HashSet<int>(mesh.Roots);
        var missing = Array.FindIndex(mesh.Meshlets, static meshlet => meshlet.Level == 0);

        foreach (var threshold in (float[])[0f, largest]) {
            Resident(text, mesh, pages, "roots", 0, threshold, roots.Contains);
            Resident(text, mesh, pages, "none", 0, threshold, static _ => false);
            Resident(text, mesh, pages, "missing", missing, threshold, page => page != missing);
        }

        for (var level = 0; level <= mesh.LevelCount; level++) {
            var k = level;
            Resident(text, mesh, pages, "level", k, 0f, page => mesh.Meshlets[page].Level >= k);
        }

        return text.ToString();
    }

    static void Resident(StringBuilder text, MeshletMesh mesh, MeshletPageSet pages, string kind, int k, float threshold, Func<int, bool> isResident) {
        text.Append("resident ").Append(kind).Append(' ').Append(Int(k)).Append(' ').Append(Float(threshold)).Append(" |");
        Values(text, MeshletCut.SelectByError(mesh, pages, threshold, isResident));
        text.Append('\n');
    }

    static string Pixels(string commit) {
        var text = Header(commit);
        float[] fovs = [MathF.PI / 3f, MathF.PI / 2f, 1.2f, 0.1f];

        foreach (var error in (float[])[0f, 0.001f, 0.01f, 0.5f, 3f]) {
            foreach (var distance in (float[])[-1f, 0f, 0.5f, 2f, 12.5f, 59f, 1000f]) {
                foreach (var fov in fovs) {
                    foreach (var height in (float[])[0f, 720f, 1080f, 2160f]) {
                        text.Append("pixel ").Append(Float(error)).Append(' ').Append(Float(distance)).Append(' ').Append(Float(fov)).Append(' ')
                            .Append(Float(height)).Append(' ').Append(Float(MeshletCut.PixelError(error, distance, fov, height))).Append('\n');
                        text.Append("error ").Append(Float(error)).Append(' ').Append(Float(distance)).Append(' ').Append(Float(fov)).Append(' ')
                            .Append(Float(height)).Append(' ').Append(Float(MeshletCut.ErrorForPixels(error, distance, fov, height))).Append('\n');
                    }
                }
            }
        }

        return text.ToString();
    }

    static StringBuilder Header(string commit) =>
        new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

    static void Values(StringBuilder text, ReadOnlySpan<int> values) {
        foreach (var value in values) {
            text.Append(' ').Append(Int(value));
        }
    }

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
