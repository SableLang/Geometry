// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Reflection;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Uv;
using Vixen.Geometry.Uv.Tests;

namespace Geometry.Oracle;

/// <summary>
///     The unwrapper's charting (#25): what Vixen's internal <c>SeamGraph</c> and <c>UvUnwrap.Detail</c> (reached
///     by reflection, serially) gave on <c>ShapeCorpus</c>'s meshes, compiled into this assembly as they are, and on a
///     few the charting tests build themselves.
/// </summary>
/// <remarks>
///     <para>
///         Two files per case. <c>uv-charts/{name}.txt</c> is in <c>OracleData</c>'s format: the mesh as Vixen built it
///         (<c>mesh input</c>), so the Sable side charts Vixen's own positions rather than its own trigonometry's.
///         <c>uv-charts/{name}-charts.txt</c> is this file's own, one record per line, a float as its IEEE bits in hex:
///         <c>settings THRESHOLD MAX-DEPTH KEEP-GROUPS MERGE-BACK FEATURE-ANGLE CONCAVITY VISIBILITY FEATURE MATERIAL
///         SYMMETRY LENGTH EXISTING DECOMPOSITION</c> (the flags 0 or 1, the decomposition <c>none</c> or
///         <c>halves</c>); <c>graph SURFACE-AREA DIAGONAL</c> and <c>exposure E ...</c>, one a face, as F64 bits;
///         <c>edge FACE-A FACE-B LENGTH CUT BARRIER</c> per edge, as F64 bits; <c>charts ID ...</c>, one a face;
///         <c>outcome COUNT BEFORE-MERGE SEAM</c> (the seam as F64 bits); <c>report SEAM NORMALIZED</c> (F32 bits);
///         and <c>warning TEXT</c> per warning, in order.
///     </para>
///     <para>A case over 600 faces goes to the sweep (<c>tools/oracle/data</c>).</para>
/// </remarks>
static class UvCharts {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        var zero = new SeamCost {
            Concavity = 0f,
            Visibility = 0f,
            Feature = 0f,
            Material = 0f,
            Symmetry = 0f,
            Length = 0f,
            Existing = 0f
        };

        // Vixen's chart corpus (UvChartTests' ChartFixtures), at the defaults.
        Case(commit, files, sweep, "sphere-cut-open", ShapeCorpus.SphereCutOpen(), new(), true);
        Case(commit, files, sweep, "cylinder-slit", ShapeCorpus.CylinderSlit(), new(), true);
        Case(commit, files, sweep, "cylinder-closed", ShapeCorpus.CylinderClosed(), new(), true);
        Case(commit, files, sweep, "torus-slit", ShapeCorpus.TorusSlit(), new(), true);
        Case(commit, files, sweep, "torus-closed", ShapeCorpus.TorusClosed(), new(), true);
        Case(commit, files, sweep, "hemisphere", ShapeCorpus.Hemisphere(), new(), true);
        Case(commit, files, sweep, "saddle", ShapeCorpus.Saddle(), new(), true);
        Case(commit, files, sweep, "strip", ShapeCorpus.Strip(), new(), true);
        Case(commit, files, sweep, "obtuse-grid", ShapeCorpus.ObtuseGrid(), new(), true);
        Case(commit, files, sweep, "sphere-nearly-closed", ShapeCorpus.SphereNearlyClosed(), new(), true);
        Case(commit, files, sweep, "dumbbell", ShapeCorpus.Dumbbell(), new(), true);
        Case(commit, files, sweep, "grouped-plate", ShapeCorpus.GroupedPlate(), new(), true);
        Case(commit, files, sweep, "bowtie", ShapeCorpus.Bowtie(), new(), true);
        Case(commit, files, sweep, "two-islands", ShapeCorpus.TwoIslands(), new(), true);
        Case(commit, files, sweep, "one-triangle", ShapeCorpus.OneTriangle(), new(), true);
        Case(commit, files, sweep, "two-triangles", ShapeCorpus.TwoTriangles(), new(), true);
        Case(commit, files, sweep, "degenerate-triangle", ShapeCorpus.WithDegenerateTriangle(), new(), true);

        // The settings the tests turn.
        Case(commit, files, sweep, "grouped-plate-fused", ShapeCorpus.GroupedPlate(), new() { KeepGroups = false }, true);
        Case(commit, files, sweep, "dumbbell-unmerged", ShapeCorpus.Dumbbell(), new(), false);
        Case(commit, files, sweep, "dumbbell-zero-weights", ShapeCorpus.Dumbbell(), new() { SeamCost = zero }, true);
        Case(commit, files, sweep, "dumbbell-halves", ShapeCorpus.Dumbbell(), new() { Decomposition = new Halves() }, true);
        Case(commit, files, sweep, "dumbbell-loose", ShapeCorpus.Dumbbell(), new() { DistortionThreshold = 100f }, true);
        Case(commit, files, sweep, "hemisphere-isometric", ShapeCorpus.Hemisphere(), new() { DistortionThreshold = 1f, MaxDepth = 4 }, true);
        Case(commit, files, sweep, "torus-closed-depth-0", ShapeCorpus.TorusClosed(), new() { MaxDepth = 0 }, true);
        Case(commit, files, sweep, "sphere-cut-open-0.0009765625", ShapeCorpus.SphereCutOpen(1f / 1024f), new(), true);

        // The existing-seam term: the plate's left half carries coordinates of its own, its groups the coplanarity guess.
        {
            var mesh = ShapeCorpus.GroupedPlate();
            var coordinates = new Vector2[mesh.CornerCount];

            for (var face = 0; face < mesh.FaceCount; face++) {
                var loop = mesh.CornersOf(face);
                var left = mesh.Faces[face].Group == 3;

                for (var corner = 0; corner < loop.Length; corner++) {
                    var position = mesh.Positions[loop[corner]];

                    coordinates[mesh.Faces[face].Start + corner] = new(position.X + (left ? 5f : 0f), position.Z);
                }
            }

            mesh.SetTexCoords(coordinates);
            mesh.GroupSource = MeshGroupSource.Coplanarity;
            Case(commit, files, sweep, "plate-textured", mesh, new(), true);
        }

        // UvFacetedGroupTests' roughened dome, its groups guessed and then called an assignment.
        {
            var mesh = Faceted(16, 16);

            Case(commit, files, sweep, "faceted", mesh, new(), true);
            mesh.GroupSource = MeshGroupSource.Assigned;
            Case(commit, files, sweep, "faceted-assigned", mesh, new(), true);
        }
    }

    static void Case(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep, string name, EditMesh mesh, UvSettings settings, bool mergeBack) {
        var into = mesh.FaceCount > 600 ? sweep : files;
        var writer = new OracleWriter(commit);

        writer.Mesh("input", mesh);
        into[$"uv-charts/{name}.txt"] = writer.ToString();

        var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");
        var cost = settings.SeamCost;

        text.Append("settings ").Append(Bits(settings.DistortionThreshold)).Append(' ').Append(Int(settings.MaxDepth)).Append(' ').Append(settings.KeepGroups ? '1' : '0').Append(' ').Append(mergeBack ? '1' : '0').Append(' ').Append(Bits(settings.FeatureAngle));

        foreach (var weight in (ReadOnlySpan<float>)[cost.Concavity, cost.Visibility, cost.Feature, cost.Material, cost.Symmetry, cost.Length, cost.Existing]) {
            text.Append(' ').Append(Bits(weight));
        }

        text.Append(' ').Append(settings.Decomposition is null ? "none" : "halves").Append('\n');

        var graphType = typeof(UvUnwrap).Assembly.GetType("Vixen.Geometry.Uv.Charting.SeamGraph") ?? throw new TypeLoadException("SeamGraph");
        var graph = graphType.GetMethod("Build", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [mesh, settings])!;
        var centroids = (Vector3[])Get(graph, "Centroids");
        var normals = (Vector3[])Get(graph, "Normals");
        var diagonal = (double)Get(graph, "Diagonal");
        var exposure = (double[])graphType.GetMethod("Exposure", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [mesh, centroids, normals, diagonal])!;

        text.Append("graph ").Append(Bits((double)Get(graph, "SurfaceArea"))).Append(' ').Append(Bits(diagonal)).Append('\n');
        text.Append("exposure");

        foreach (var value in exposure) {
            text.Append(' ').Append(Bits(value));
        }

        text.Append('\n');

        var faceA = (int[])Get(graph, "EdgeFaceA");
        var faceB = (int[])Get(graph, "EdgeFaceB");
        var lengths = (double[])Get(graph, "EdgeLengths");
        var cut = (double[])Get(graph, "Cut");
        var barrier = (double[])Get(graph, "Barrier");

        for (var edge = 0; edge < faceA.Length; edge++) {
            text.Append("edge ").Append(Int(faceA[edge])).Append(' ').Append(Int(faceB[edge])).Append(' ').Append(Bits(lengths[edge])).Append(' ').Append(Bits(cut[edge])).Append(' ').Append(Bits(barrier[edge])).Append('\n');
        }

        var outcome = Detail(mesh, settings, mergeBack);
        var chartOfFace = (int[])Get(outcome, "ChartOfFace");

        text.Append("charts");

        foreach (var chart in chartOfFace) {
            text.Append(' ').Append(Int(chart));
        }

        text.Append('\n');
        text.Append("outcome ").Append(Int((int)Get(outcome, "ChartCount"))).Append(' ').Append(Int((int)Get(outcome, "BeforeMerge"))).Append(' ').Append(Bits((double)Get(outcome, "SeamLength"))).Append('\n');

        var report = (UvReport)Get(outcome, "Report");

        text.Append("report ").Append(Bits(report.SeamLength)).Append(' ').Append(Bits(report.SeamLengthNormalized)).Append('\n');

        foreach (var warning in report.Warnings) {
            text.Append("warning ").Append(warning).Append('\n');
        }

        into[$"uv-charts/{name}-charts.txt"] = text.ToString();
    }

    // UvUnwrap.Detail(mesh, settings, scheduler: null, batch: 0, mergeBack), internal to Vixen.
    static object Detail(EditMesh mesh, UvSettings settings, bool mergeBack) {
        var method = typeof(UvUnwrap).GetMethod("Detail", BindingFlags.NonPublic | BindingFlags.Static, [typeof(EditMesh), typeof(UvSettings), typeof(Vixen.Core.Threading.JobScheduler), typeof(int), typeof(bool)])
            ?? throw new MissingMethodException("UvUnwrap.Detail");

        return method.Invoke(null, [mesh, settings, null, 0, mergeBack])!;
    }

    static object Get(object target, string property) =>
        target.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(target)!;

    static string Bits(float value) => BitConverter.SingleToUInt32Bits(value).ToString("x8", CultureInfo.InvariantCulture);

    static string Bits(double value) => BitConverter.DoubleToUInt64Bits(value).ToString("x16", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>A decomposition into the region's first half and the rest: deterministic and geometrically silly.</summary>
    sealed class Halves : IChartDecomposition {
        public IReadOnlyList<int> Decompose(EditMesh mesh, IReadOnlyList<int> faces, int parts) {
            var split = new int[faces.Count];

            for (var index = 0; index < faces.Count; index++) {
                split[index] = index < faces.Count / 2 ? 0 : 1;
            }

            return split;
        }
    }

    /// <summary>UvFacetedGroupTests.Faceted, as it is (internal to Vixen's tests).</summary>
    static EditMesh Faceted(int around, int up) {
        var positions = new List<Vector3>();
        var indices = new List<int>();

        for (var ring = 0; ring <= up; ring++) {
            var phi = MathF.PI * 0.5f * ring / up;

            for (var step = 0; step < around; step++) {
                var theta = MathF.Tau * step / around;
                var noise = ((ring * 73856093) ^ (step * 19349663) ^ ((ring + step) * 83492791)) & 0xFFFF;
                var rough = 1f + 0.02f * noise / 0xFFFF;

                positions.Add(rough * new Vector3(MathF.Cos(theta) * MathF.Cos(phi), MathF.Sin(phi), MathF.Sin(theta) * MathF.Cos(phi)));
            }
        }

        for (var ring = 0; ring < up; ring++) {
            for (var step = 0; step < around; step++) {
                var next = (step + 1) % around;
                var low = ring * around;
                var high = (ring + 1) * around;

                indices.AddRange([low + step, high + step, high + next]);
                indices.AddRange([low + step, high + next, low + next]);
            }
        }

        return EditMesh.FromTriangles([..positions], [..indices]);
    }
}
