// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry.Remeshing;

namespace Geometry.Oracle;

/// <summary>
///     The remesher's field stage (#38): <c>CurvatureField.Build</c>, <c>CrossFieldSolver.Solve</c> (serial),
///     <c>SingularityPass.Extract</c> and <c>Place</c>, and <c>DensityField.Build</c>, on the conditioned meshes
///     and feature graphs of <c>Features.cs</c>, stage by stage as #54 describes: the Sable side reads the view
///     and the graph from <c>features/{input}.txt</c>, and is given Vixen's curvature for the solve, the
///     placement and the density, and Vixen's solved field for the placement, so a difference is one stage's.
///     The five types are internal to Vixen, so they are compiled into this assembly (<c>Oracle.csproj</c>);
///     Vixen is not changed.
/// </summary>
/// <remarks>
///     <para>
///         One file per case, <c>fields/{name}.txt</c>, read by <c>OracleField</c>, one record per line:
///         <c>input NAME</c> (the features record the view, its feature settings, curves and graph come from),
///         <c>settings ADAPTIVITY ITERATIONS QUADS LENGTH</c>, <c>mask</c> (the density mask, a whole list on one
///         line, absent when empty); then per vertex <c>curvature MAX MIN DX DY DZ DEFECT</c>, per vertex
///         <c>field x y z</c> (the solve), <c>energy MEAN MAX</c> and <c>singularities TRIANGLE INDEX ...</c> of it;
///         per vertex <c>placed x y z</c>, <c>cancelled N</c>, <c>placed-energy MEAN MAX</c> and
///         <c>placed-singularities ...</c>; and <c>base B</c> and <c>targets ...</c> of the density. Floats are
///         <c>"R"</c>.
///     </para>
///     <para>Every features case at its own settings (the field's at Vixen's defaults), and a few with the field's
///     settings varied; a case whose view is over 3,000 triangles goes to the sweep, as its input does.</para>
/// </remarks>
static class Fields {
    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        var inputs = Features.Cases().ToDictionary(static entry => entry.Name);
        var cases = new List<(string Name, string Input, RemeshSettings Settings)>();

        foreach (var (name, _, settings, _) in inputs.Values) {
            cases.Add((name, name, settings));
        }

        var sphere = inputs["sphere"];
        var cylinder = inputs["cylinder"];

        cases.Add(("sphere-adaptivity-0", "sphere", sphere.Settings with { Adaptivity = 0f }));
        cases.Add(("sphere-adaptivity-1", "sphere", sphere.Settings with { Adaptivity = 1f }));
        cases.Add(("sphere-iterations-0", "sphere", sphere.Settings with { FieldIterations = 0 }));
        cases.Add(("cylinder-adaptivity-0", "cylinder", cylinder.Settings with { Adaptivity = 0f }));
        cases.Add(("cylinder-adaptivity-1", "cylinder", cylinder.Settings with { Adaptivity = 1f }));
        cases.Add(("two-boxes-length", "two-boxes", inputs["two-boxes"].Settings with { TargetEdgeLength = 0.1f }));
        cases.Add(("box-quads-400", "box", inputs["box"].Settings with { TargetQuads = 400 }));
        cases.Add(("staircase-adaptivity-1", "staircase", inputs["staircase"].Settings with { Adaptivity = 1f }));

        // DensityFieldTests' painted hemisphere: dense where x > 0.
        var mask = new float[sphere.Mesh.VertexCount];

        for (var vertex = 0; vertex < mask.Length; vertex++) {
            mask[vertex] = sphere.Mesh.Positions[vertex].X > 0f ? 2f : 1f;
        }

        cases.Add(("sphere-mask", "sphere", sphere.Settings with { DensityMask = mask }));

        foreach (var (name, input, settings) in cases) {
            var (_, mesh, _, curves) = inputs[input];
            var features = FeatureDetector.Detect(mesh, settings, curves);
            var curvature = CurvatureField.Build(mesh);
            var field = CrossFieldSolver.Solve(mesh, settings, features, curvature);
            var placed = SingularityPass.Place(mesh, settings, features, curvature, field, out var cancelled);
            var density = DensityField.Build(mesh, settings, features, curvature);
            var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

            text.Append("input ").Append(input).Append('\n');
            text.Append("settings ").Append(Float(settings.Adaptivity)).Append(' ').Append(Int(settings.FieldIterations))
                .Append(' ').Append(Int(settings.TargetQuads)).Append(' ').Append(Float(settings.TargetEdgeLength)).Append('\n');

            if (settings.DensityMask.Count > 0) {
                text.Append("mask");

                foreach (var value in settings.DensityMask) {
                    text.Append(' ').Append(Float(value));
                }

                text.Append('\n');
            }

            for (var vertex = 0; vertex < mesh.VertexCount; vertex++) {
                var direction = curvature.Direction(vertex);

                text.Append("curvature ").Append(Float(curvature.Maximum(vertex))).Append(' ').Append(Float(curvature.Minimum(vertex)))
                    .Append(' ').Append(Float(direction.X)).Append(' ').Append(Float(direction.Y)).Append(' ').Append(Float(direction.Z))
                    .Append(' ').Append(Float(curvature.AngleDefect(vertex))).Append('\n');
            }

            Field(text, "field", "energy", "singularities", mesh, field);
            Field(text, "placed", "placed-energy", "placed-singularities", mesh, placed, cancelled);
            text.Append("base ").Append(Float(density.Base)).Append('\n');
            text.Append("targets");

            foreach (var target in density.Targets) {
                text.Append(' ').Append(Float(target));
            }

            text.Append('\n');
            (mesh.TriangleCount > 3000 ? sweep : files)[$"fields/{name}.txt"] = text.ToString();
        }
    }

    static void Field(StringBuilder text, string keyword, string energy, string singularities, ManifoldMesh mesh, CrossField field, int? cancelled = null) {
        foreach (var direction in field.Directions) {
            text.Append(keyword).Append(' ').Append(Float(direction.X)).Append(' ').Append(Float(direction.Y)).Append(' ').Append(Float(direction.Z)).Append('\n');
        }

        if (cancelled is { } count) {
            text.Append("cancelled ").Append(Int(count)).Append('\n');
        }

        text.Append(energy).Append(' ').Append(Float(field.Energy(mesh))).Append(' ').Append(Float(field.MaxDeviation(mesh))).Append('\n');
        text.Append(singularities);

        foreach (var single in SingularityPass.Extract(mesh, field)) {
            text.Append(' ').Append(Int(single.Triangle)).Append(' ').Append(Int(single.Index));
        }

        text.Append('\n');
    }

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
