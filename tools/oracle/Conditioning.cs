// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;
using Vixen.Geometry.Remeshing.Tests;

namespace Geometry.Oracle;

/// <summary>
///     The remesher's conditioning (#36): <c>MeshConditioner.Condition</c> on every mesh of the
///     <c>BrokenMeshes</c> corpus and on a sphere with two holes. The conditioner, the pre-remesh, the
///     shrinkwrap and the winding-number field are internal to Vixen, so they are compiled into this assembly
///     (<c>Oracle.csproj</c>), as is the test project's <c>BrokenMeshes.cs</c>; Vixen is not changed.
/// </summary>
/// <remarks>
///     <para>
///         One file per mesh, <c>conditioning/{name}.txt</c>, in <c>OracleData</c>'s format: <c>mesh source</c>,
///         the input; <c>mesh bare</c>, the conditioned view's <c>ToEditMesh()</c> with no pre-remesh round
///         (<c>PreRemeshIterations = 0</c>, everything else the default); and <c>mesh filled</c>, the same with
///         <c>FillHoles</c> on at a <c>HoleSize</c> of 0.3, which is what the order of the hole fill shows in.
///     </para>
///     <para>
///         And <c>conditioning/reports.txt</c>, one line per mesh and case:
///         <c>report NAME CASE welded reoriented unorientable despecked cut filled shrinkwrapped triangles
///         vertices closed consistent solid manifold</c>, the booleans 0 or 1, for the cases <c>bare</c>,
///         <c>filled</c>, <c>default</c> (the default settings: five pre-remesh rounds) and, for
///         <c>self-intersecting</c> only, <c>shrinkwrap</c> (no round, the shrinkwrap on).
///     </para>
///     <para>
///         The files of the meshes of more than 2,000 source triangles go to the sweep; the reports do not.
///     </para>
/// </remarks>
static class Conditioning {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        var reports = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");
        var bare = new ConditioningSettings { PreRemeshIterations = 0 };
        var filled = new ConditioningSettings { PreRemeshIterations = 0, FillHoles = true, HoleSize = 0.3f };

        foreach (var (name, mesh) in BrokenMeshes.Corpus().Append(("two-holes", TwoHoles()))) {
            var writer = new OracleWriter(commit);

            writer.Mesh("source", mesh);
            writer.Mesh("bare", Run(reports, name, "bare", mesh, bare));
            writer.Mesh("filled", Run(reports, name, "filled", mesh, filled));
            Run(reports, name, "default", mesh, new ConditioningSettings());

            if (name == "self-intersecting") {
                Run(reports, name, "shrinkwrap", mesh, new ConditioningSettings { PreRemeshIterations = 0, Shrinkwrap = true });
            }

            (mesh.Triangulate().Length / 3 > 2000 ? sweep : files)[$"conditioning/{name}.txt"] = writer.ToString();
        }

        files["conditioning/reports.txt"] = reports.ToString();
    }

    /// <summary>A default sphere with faces 40 and 200 left out: two holes of four sides, far apart.</summary>
    static EditMesh TwoHoles() {
        var sphere = MeshShapes.Create(ShapeKind.Sphere);
        var mesh = new EditMesh();

        foreach (var position in sphere.Positions) {
            mesh.AddPosition(position);
        }

        for (var face = 0; face < sphere.FaceCount; face++) {
            if (face != 40 && face != 200) {
                mesh.AddFace(sphere.CornersOf(face), sphere.Faces[face].Group);
            }
        }

        return mesh;
    }

    static EditMesh Run(StringBuilder reports, string name, string label, EditMesh mesh, ConditioningSettings settings) {
        var view = MeshConditioner.Condition(mesh, settings, out var report);
        var result = view.ToEditMesh();

        reports.Append("report ").Append(name).Append(' ').Append(label);

        foreach (var value in (int[])[
                     report.Welded, report.Reoriented, report.Unorientable, report.Despecked, report.Cut, report.Filled,
                     report.Shrinkwrapped ? 1 : 0, report.Triangles, view.VertexCount,
                     report.Mesh.IsClosed ? 1 : 0, report.Mesh.IsConsistent ? 1 : 0, report.Mesh.IsSolid ? 1 : 0,
                     report.Mesh.IsManifold ? 1 : 0
                 ]) {
            reports.Append(' ').Append(value.ToString(CultureInfo.InvariantCulture));
        }

        reports.Append('\n');
        return result;
    }
}
