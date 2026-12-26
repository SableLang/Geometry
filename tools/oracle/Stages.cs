// SPDX-License-Identifier: Apache-2.0

using Vixen.Geometry.Remeshing;

namespace Geometry.Oracle;

/// <summary>
///     What the remesher's stages make of one conditioned mesh, each from the one before it, run once: the records of
///     <c>features/</c>, <c>fields/</c>, <c>layout/</c>, <c>quantize/</c>, <c>extract/</c> and <c>atlas/</c> under one
///     name are of the same run, and fit each other (#279).
/// </summary>
sealed class Stages {
    static List<Stages>? all;

    readonly Lazy<PatchLayout> layout;

    /// <summary>The stages of a mesh, up to the density and the singularities; the layout when it is asked for.</summary>
    public Stages(string name, ManifoldMesh mesh, RemeshSettings settings, IReadOnlyList<FeatureCurve> curves) {
        Name = name;
        Mesh = mesh;
        Settings = settings;
        Curves = curves;
        Features = FeatureDetector.Detect(mesh, settings, curves);
        Curvature = CurvatureField.Build(mesh);
        Solved = CrossFieldSolver.Solve(mesh, settings, Features, Curvature);
        Field = SingularityPass.Place(mesh, settings, Features, Curvature, Solved, out var canceled);
        Canceled = canceled;
        Density = DensityField.Build(mesh, settings, Features, Curvature);
        Singularities = SingularityPass.Extract(mesh, Field);
        layout = new(() => PatchLayout.Build(mesh, Field, Features, Density, Singularities));
    }

    /// <summary>Those of every case of <c>Features.Cases</c>, in its order.</summary>
    public static List<Stages> All => all ??= [..Oracle.Features.Cases().Select(static entry => new Stages(entry.Name, entry.Mesh, entry.Settings, entry.Curves))];

    public string Name { get; }

    public ManifoldMesh Mesh { get; }

    public RemeshSettings Settings { get; }

    public IReadOnlyList<FeatureCurve> Curves { get; }

    public FeatureGraph Features { get; }

    public CurvatureField Curvature { get; }

    /// <summary>The cross field as solved.</summary>
    public CrossField Solved { get; }

    /// <summary>The cross field with its singularities placed, which the layout follows.</summary>
    public CrossField Field { get; }

    /// <summary>How many pairs of singularities placing them canceled.</summary>
    public int Canceled { get; }

    public DensityField Density { get; }

    public List<FieldSingularity> Singularities { get; }

    public PatchLayout Layout => layout.Value;

    /// <summary>Where a record of this mesh goes: over 3,000 triangles, to what is not committed.</summary>
    public SortedDictionary<string, string> Of(SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) =>
        Mesh.TriangleCount > 3000 ? sweep : files;
}
