// SPDX-License-Identifier: Apache-2.0

using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Uv;
using Vixen.Geometry.Uv.Tests;

namespace Geometry.Oracle;

/// <summary>
///     The unwrapper's flattening (#24, #52): what Vixen's internal <c>UvUnwrap.Detail</c> (reached by reflection,
///     serially) gave on <c>ShapeCorpus</c>'s meshes, compiled into this assembly as they are, under the chart
///     assignments and settings of Vixen's flatten tests.
/// </summary>
/// <remarks>
///     <para>
///         Two files per case. <c>uv/flatten/{name}.txt</c> is in <c>OracleData</c>'s format: the mesh as Vixen built
///         it (<c>mesh input</c>), so the Sable side flattens Vixen's own positions rather than its own trigonometry's.
///         <c>uv/flatten/{name}-islands.txt</c> is this file's own, one record per line, every float as its IEEE bits in
///         hex: <c>settings THRESHOLD FLATTEN-ITERATIONS SOLVER-ITERATIONS</c>, <c>charts ID ...</c> (one a face), then
///         per island <c>island CHART MINX MINY MAXX MAXY SCALE</c>, a <c>corner CORNER X Y</c> per corner and
///         <c>island-distortion ANGULAR AREA L2 LINF FLIPPED</c>; <c>refused CHART REASON FLIPPED</c> per refusal (the
///         reason as its byte); <c>report CHARTS TRIANGLES ANGULAR AREA L2 LINF FLIPPED</c>; and <c>warning TEXT</c> per
///         warning, in order.
///     </para>
///     <para>
///         A case over 1,500 faces, or one of the larger corpus meshes, goes to the sweep (<c>tools/oracle/data</c>).
///     </para>
/// </remarks>
static class Uv {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        // The fixtures, committed.
        Case(commit, files, "cylinder-slit", ShapeCorpus.CylinderSlit(), null, new());
        Case(commit, files, "strip", ShapeCorpus.Strip(), null, new());
        Case(commit, files, "one-triangle", ShapeCorpus.OneTriangle(), null, new());
        Case(commit, files, "two-triangles", ShapeCorpus.TwoTriangles(), null, new());
        Case(commit, files, "with-degenerate-triangle", ShapeCorpus.WithDegenerateTriangle(), null, new());
        Case(commit, files, "two-islands", ShapeCorpus.TwoIslands(), null, new());
        Case(commit, files, "bowtie", ShapeCorpus.Bowtie(), null, new());
        Case(commit, files, "cylinder-closed", ShapeCorpus.CylinderClosed(), null, new());
        Case(commit, files, "obtuse-grid", ShapeCorpus.ObtuseGrid(), null, new());
        Case(commit, files, "obtuse-grid-tight", ShapeCorpus.ObtuseGrid(), null, new() { DistortionThreshold = 1f });

        {
            // UvFlattenTopologyTests' interior patch of the closed cylinder.
            var mesh = ShapeCorpus.CylinderClosed();
            var charts = ShapeCorpus.OneChart(mesh);

            charts[5 * 12 + 5] = 1;
            charts[5 * 12 + 6] = 1;
            Case(commit, files, "cylinder-closed-patch", mesh, charts, new());
        }

        {
            // UvFlattenTests' sparse ids, and its contiguous half left out.
            var mesh = ShapeCorpus.Saddle();
            var sparse = ShapeCorpus.Strips(mesh, 4);
            var half = ShapeCorpus.Strips(mesh, 2);

            for (var face = 0; face < sparse.Length; face++) {
                sparse[face] = sparse[face] * 7 + 100;
                half[face] = half[face] == 1 ? -1 : half[face];
            }

            Case(commit, sweep, "saddle-sparse", mesh, sparse, new());
            Case(commit, sweep, "saddle-half", mesh, half, new());
        }

        // The corpus, in the sweep.
        Case(commit, sweep, "sphere-cut-open", ShapeCorpus.SphereCutOpen(), null, new());
        Case(commit, sweep, "sphere-cut-open-lscm", ShapeCorpus.SphereCutOpen(), null, new() { FlattenIterations = 0 });
        Case(commit, sweep, "sphere-cut-open-48", ShapeCorpus.SphereCutOpen(), ShapeCorpus.Strips(ShapeCorpus.SphereCutOpen(), 48), new());
        Case(commit, sweep, "torus-slit", ShapeCorpus.TorusSlit(), null, new());
        Case(commit, sweep, "hemisphere", ShapeCorpus.Hemisphere(), null, new());
        Case(commit, sweep, "hemisphere-24", ShapeCorpus.Hemisphere(), ShapeCorpus.Strips(ShapeCorpus.Hemisphere(), 24), new());
        Case(commit, sweep, "saddle", ShapeCorpus.Saddle(), null, new());
        Case(commit, sweep, "sphere-nearly-closed", ShapeCorpus.SphereNearlyClosed(), null, new());

        {
            // UvFlattenTopologyTests' genus-one chart with one boundary loop.
            var mesh = ShapeCorpus.TorusClosed();
            var charts = ShapeCorpus.OneChart(mesh);

            charts[0] = -1;
            Case(commit, sweep, "torus-closed-slit", mesh, charts, new());
            Case(commit, sweep, "torus-closed", mesh, null, new());
        }

        foreach (var scale in (ReadOnlySpan<float>)[1f / 1024f, 1024f, 1e-3f, 1e+3f]) {
            var label = scale.ToString("R", CultureInfo.InvariantCulture);

            Case(commit, sweep, $"sphere-cut-open-{label}", ShapeCorpus.SphereCutOpen(scale), null, new());
            Case(commit, sweep, $"torus-slit-{label}", ShapeCorpus.TorusSlit(scale), null, new());
        }

        Case(commit, sweep, "torus-slit-16", ShapeCorpus.TorusSlit(), ShapeCorpus.Strips(ShapeCorpus.TorusSlit(), 16), new());
    }

    static void Case(string commit, SortedDictionary<string, string> into, string name, EditMesh mesh, int[]? charts, UvSettings settings) {
        charts ??= ShapeCorpus.OneChart(mesh);

        var writer = new OracleWriter(commit);

        writer.Mesh("input", mesh);
        into[$"uv/flatten/{name}.txt"] = writer.ToString();

        var outcome = Detail(mesh, charts, settings);
        var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        text.Append("settings ").Append(Bits(settings.DistortionThreshold)).Append(' ').Append(Int(settings.FlattenIterations)).Append(' ').Append(Int(settings.SolverIterations)).Append('\n');
        text.Append("charts");

        foreach (var chart in charts) {
            text.Append(' ').Append(Int(chart));
        }

        text.Append('\n');

        var islands = (IReadOnlyList<UvIsland>)Get(outcome, "Islands");
        var chartOfIsland = (IReadOnlyList<int>)Get(outcome, "ChartOfIsland");
        var distortion = (IReadOnlyList<UvDistortion>)Get(outcome, "Distortion");

        for (var index = 0; index < islands.Count; index++) {
            var island = islands[index];

            text.Append("island ").Append(Int(chartOfIsland[index])).Append(' ').Append(Bits(island.Minimum.X)).Append(' ').Append(Bits(island.Minimum.Y)).Append(' ').Append(Bits(island.Maximum.X)).Append(' ').Append(Bits(island.Maximum.Y)).Append(' ').Append(Bits(island.Scale)).Append('\n');

            for (var corner = 0; corner < island.Corners.Count; corner++) {
                text.Append("corner ").Append(Int(island.Corners[corner])).Append(' ').Append(Bits(island.Coordinates[corner].X)).Append(' ').Append(Bits(island.Coordinates[corner].Y)).Append('\n');
            }

            text.Append("island-distortion ").Append(Distortion(distortion[index])).Append('\n');
        }

        foreach (var refused in (IEnumerable)Get(outcome, "Refused")) {
            text.Append("refused ").Append(Int((int)Get(refused, "Chart"))).Append(' ').Append(Int(Convert.ToInt32(Get(refused, "Reason"), CultureInfo.InvariantCulture))).Append(' ').Append(Int((int)Get(refused, "Flipped"))).Append('\n');
        }

        var report = (UvReport)Get(outcome, "Report");

        text.Append("report ").Append(Int(report.ChartCount)).Append(' ').Append(Int(report.Stages[0].Elements)).Append(' ').Append(Distortion(report.Distortion)).Append('\n');

        foreach (var warning in report.Warnings) {
            text.Append("warning ").Append(warning).Append('\n');
        }

        into[$"uv/flatten/{name}-islands.txt"] = text.ToString();
    }

    // UvUnwrap.Detail(mesh, charts, settings, scheduler: null, batch: 0), internal to Vixen.
    static object Detail(EditMesh mesh, int[] charts, UvSettings settings) {
        var method = typeof(UvUnwrap).GetMethod("Detail", BindingFlags.NonPublic | BindingFlags.Static, [typeof(EditMesh), typeof(IReadOnlyList<int>), typeof(UvSettings), typeof(Vixen.Core.Threading.JobScheduler), typeof(int)])
            ?? throw new MissingMethodException("UvUnwrap.Detail");

        return method.Invoke(null, [mesh, charts, settings, null, 0])!;
    }

    static object Get(object target, string property) =>
        target.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(target)!;

    static string Distortion(UvDistortion value) =>
        $"{Bits(value.Angular)} {Bits(value.Area)} {Bits(value.StretchL2)} {Bits(value.StretchLInf)} {Int(value.Flipped)}";

    static string Bits(float value) => BitConverter.SingleToUInt32Bits(value).ToString("x8", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
