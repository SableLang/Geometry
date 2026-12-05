// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Reflection;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Rendering.VirtualGeometry;

namespace Geometry.Oracle;

/// <summary>
///     The cluster DAG's oracle (#56, #58): Vixen's <c>MeshletBuilder.Build</c> on the meshes of its tests
///     under the settings its tests use, written to <c>cluster-dag/{name}.txt</c>, so the Sable build can
///     be held to it bit for bit; and what <c>MeshletValidator.Validate</c> says of each, and of the DAGs
///     <c>MeshletValidatorTests.cs</c> breaks by hand (<c>cluster-dag/validate.txt</c>).
/// </summary>
/// <remarks>
///     <para>
///         A file of its own format, one record per line: <c>settings maxTriangles maxVertices groupSize
///         simplifyRatio fallbackTriangles maxLevels lockClusterBoundaries unlockGroupBoundaries</c> (the
///         last two 0 or 1); the input as <c>position x y z</c> and <c>texcoord u v</c> per vertex,
///         <c>indices ...</c>, and for a skinned mesh <c>bones ...</c> and <c>weights ...</c> (four a
///         vertex); then the DAG: <c>meshlet</c> per cluster (vertex offset and count, triangle offset and
///         count, bounds minimum and maximum, cone axis and cosine, error, parent error, level, group,
///         source, material, first bone, bone count), <c>group level error children... | parents...</c>
///         per group, <c>vertices ...</c>, <c>triangles ...</c> (the corner bytes), <c>roots ...</c>,
///         <c>levels n</c> and <c>fallback ...</c>; then <c>problem SENTENCE</c> for each thing the
///         validator says of it, none for a valid DAG. Floats as <c>float.ToString("R")</c>, infinities
///         spelled <c>Infinity</c>. The build runs sequentially; Vixen's own test holds the parallel build
///         to it.
///     </para>
///     <para>
///         The input is written once for each mesh, with its default settings (and in <c>strip.txt</c> and
///         <c>cylinder.txt</c>); a variant (<c>{mesh}-{variant}.txt</c>) has none, as its input is the
///         Sable fixture the self-test holds to the default file's. The variants are the settings of
///         Vixen's tests: <c>small</c> (64 triangles, 48 vertices), <c>fallback-800</c>,
///         <c>fallback-1</c>, and the two sabotages, <c>lock-clusters</c> and <c>unlock-groups</c>, whose
///         flags are internal to Vixen and set by reflection. <c>sphere-4</c>'s variants go to the sweep.
///     </para>
///     <para>
///         <c>validate.txt</c>: <c>case NAME</c>, then <c>problem SENTENCE</c> for each problem, for the
///         hand-broken DAGs of <c>MeshletValidatorTests.cs</c>, each made as that test makes it.
///     </para>
/// </remarks>
static class ClusterDag {
    static readonly (string Name, Func<MeshletBuildSettings, MeshletBuildSettings> Change)[] Variants = [
        ("small", static settings => settings with { MaxTriangles = 64, MaxVertices = 48 }),
        ("fallback-800", static settings => settings with { FallbackTriangles = 800 }),
        ("fallback-1", static settings => settings with { FallbackTriangles = 1 }),
        ("lock-clusters", static settings => Sabotage(settings, "LockClusterBoundaries")),
        ("unlock-groups", static settings => Sabotage(settings, "UnlockGroupBoundaries")),
    ];

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        var sequential = new MeshletBuildSettings { Parallel = false };

        foreach (var (name, mesh) in Meshes()) {
            var defaults = name == "strip" ? "strip-default" : name;

            files[$"cluster-dag/{defaults}.txt"] = Case(commit, mesh, sequential, input: true);

            foreach (var (variant, change) in Variants) {
                (name == "sphere-4" ? sweep : files)[$"cluster-dag/{name}-{variant}.txt"] = Case(commit, mesh, change(sequential), input: false);
            }
        }

        files["cluster-dag/strip.txt"] = Case(commit, Strip(), new() { MaxTriangles = 4, GroupSize = 2, Parallel = false }, input: true);
        files["cluster-dag/cylinder.txt"] = Case(commit, Cylinder(16, 8), new() { MaxTriangles = 16, GroupSize = 4, FallbackTriangles = 100, Parallel = false }, input: true);
        files["cluster-dag/validate.txt"] = Validate(commit);
    }

    /// <summary>The meshes of <c>MeshletBuilderTests.cs</c> and <c>MeshletValidatorTests.cs</c>, by the names their files take.</summary>
    internal static (string Name, MeshletBuildInput Mesh)[] Meshes() => [
        ("sphere-2", Shapes.Sphere(2)),
        ("sphere-3", Shapes.Sphere(3)),
        ("sphere-4", Shapes.Sphere(4)),
        ("grid-8", Shapes.Grid(8)),
        ("grid-24", Shapes.Grid(24)),
        ("grid-16-skinned", Skinned(Shapes.Grid(16))),
        ("strip", Strip()),
    ];

    /// <summary>
    ///     <c>MeshletBuilderTests.SkinnedClustersCarryTheBonesTheyTouch</c>' grid, line for line: a bone a
    ///     row, <c>(int)(z * 16)</c>, of weight 1.
    /// </summary>
    internal static MeshletBuildInput Skinned(MeshletBuildInput grid) {
        var bones = new int[grid.VertexCount * 4];
        var weights = new float[grid.VertexCount * 4];

        for (var vertex = 0; vertex < grid.VertexCount; vertex++) {
            bones[vertex * 4] = (int)(grid.Positions[vertex].Z * 16);
            weights[vertex * 4] = 1f;
        }

        return grid with { BoneIndices = bones, BoneWeights = weights };
    }

    /// <summary>One of the sabotages, an <c>internal init</c> Vixen keeps for its tests, set by reflection.</summary>
    static MeshletBuildSettings Sabotage(MeshletBuildSettings settings, string flag) {
        object boxed = settings;

        Property(flag).SetValue(boxed, true);
        return (MeshletBuildSettings)boxed;
    }

    static bool Flag(MeshletBuildSettings settings, string flag) => (bool)Property(flag).GetValue(settings)!;

    static PropertyInfo Property(string flag) =>
        typeof(MeshletBuildSettings).GetProperty(flag, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!;

    /// <summary>The hand-broken DAGs of <c>MeshletValidatorTests.cs</c>, each broken as its test breaks it, and what the validator says.</summary>
    static string Validate(string commit) {
        var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");
        var sphere3 = Shapes.Sphere(3);
        var sphere2 = Shapes.Sphere(2);
        var built3 = MeshletBuilder.Build(sphere3, new() { Parallel = false });
        var built2 = MeshletBuilder.Build(sphere2, new() { Parallel = false });

        void Case(string name, MeshletMesh mesh, MeshletBuildInput source) {
            text.Append("case ").Append(name).Append('\n');
            Problems(text, MeshletValidator.Validate(mesh, source));
        }

        var child = built3.Groups[0].Children[0];
        var leaf = Array.FindIndex(built3.Meshlets, static meshlet => meshlet.Level == 0);

        Case("error-not-increasing", built3 with { Groups = [..built3.Groups.Select((group, index) => index == 0 ? group with { Error = built3.Meshlets[group.Children[0]].Error } : group)] }, sphere3);
        Case("parent-error", built3 with { Meshlets = [..built3.Meshlets.Select((meshlet, index) => index == child ? meshlet with { ParentError = meshlet.ParentError * 2f } : meshlet)] }, sphere3);
        Case("lost-triangle", built3 with { Meshlets = [..built3.Meshlets.Select((meshlet, index) => index == leaf ? meshlet with { TriangleCount = meshlet.TriangleCount - 1 } : meshlet)] }, sphere3);
        Case("past-the-shared-arrays", built2 with { Meshlets = [..built2.Meshlets.Select((meshlet, index) => index == 0 ? meshlet with { VertexOffset = built2.Vertices.Length } : meshlet)] }, sphere2);
        Case("no-clusters", new(), sphere2);

        return text.ToString();
    }

    static void Problems(StringBuilder text, IEnumerable<string> problems) {
        foreach (var problem in problems) {
            text.Append("problem ").Append(problem).Append('\n');
        }
    }

    /// <summary>
    ///     The seamed 16 × 8 cylinder of <c>Simplifier.cs</c>, line for line: its first and last columns share
    ///     positions and differ in the texture coordinate's u, so a UV seam runs up one side.
    /// </summary>
    internal static MeshletBuildInput Cylinder(int sides, int rings) {
        var positions = new List<Vector3>();
        var texcoords = new List<Vector2>();
        var indices = new List<int>();

        for (var ring = 0; ring <= rings; ring++) {
            for (var side = 0; side <= sides; side++) {
                var angle = side % sides * (2 * MathF.PI / sides);

                positions.Add(new(MathF.Cos(angle), (float)ring / rings, MathF.Sin(angle)));
                texcoords.Add(new((float)side / sides, (float)ring / rings));
            }
        }

        for (var ring = 0; ring < rings; ring++) {
            for (var side = 0; side < sides; side++) {
                var a = ring * (sides + 1) + side;
                var b = a + sides + 1;

                indices.AddRange([a, b, a + 1, a + 1, b, b + 1]);
            }
        }

        return new() { Positions = [..positions], TexCoords = [..texcoords], Indices = [..indices] };
    }

    static string Case(string commit, MeshletBuildInput mesh, MeshletBuildSettings settings, bool input) {
        var built = MeshletBuilder.Build(mesh, settings);
        var text = new StringBuilder().Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        text.Append("settings ").Append(Int(settings.MaxTriangles)).Append(' ').Append(Int(settings.MaxVertices)).Append(' ')
            .Append(Int(settings.GroupSize)).Append(' ').Append(Float(settings.SimplifyRatio)).Append(' ')
            .Append(Int(settings.FallbackTriangles)).Append(' ').Append(Int(settings.MaxLevels)).Append(' ')
            .Append(Flag(settings, "LockClusterBoundaries") ? '1' : '0').Append(' ')
            .Append(Flag(settings, "UnlockGroupBoundaries") ? '1' : '0').Append('\n');

        if (input) {
            foreach (var position in mesh.Positions) {
                text.Append("position ").Append(Float(position.X)).Append(' ').Append(Float(position.Y)).Append(' ').Append(Float(position.Z)).Append('\n');
            }

            foreach (var texCoord in mesh.TexCoords) {
                text.Append("texcoord ").Append(Float(texCoord.X)).Append(' ').Append(Float(texCoord.Y)).Append('\n');
            }

            Line(text, "indices", mesh.Indices);

            if (mesh.BoneWeights.Length > 0) {
                Line(text, "bones", mesh.BoneIndices);
                text.Append("weights");

                foreach (var weight in mesh.BoneWeights) {
                    text.Append(' ').Append(Float(weight));
                }

                text.Append('\n');
            }
        }

        foreach (var meshlet in built.Meshlets) {
            text.Append("meshlet ").Append(Int(meshlet.VertexOffset)).Append(' ').Append(Int(meshlet.VertexCount)).Append(' ')
                .Append(Int(meshlet.TriangleOffset)).Append(' ').Append(Int(meshlet.TriangleCount));

            foreach (var value in (float[])[
                         meshlet.Bounds.Minimum.X, meshlet.Bounds.Minimum.Y, meshlet.Bounds.Minimum.Z,
                         meshlet.Bounds.Maximum.X, meshlet.Bounds.Maximum.Y, meshlet.Bounds.Maximum.Z,
                         meshlet.ConeAxis.X, meshlet.ConeAxis.Y, meshlet.ConeAxis.Z, meshlet.ConeCosine,
                         meshlet.Error, meshlet.ParentError
                     ]) {
                text.Append(' ').Append(Float(value));
            }

            foreach (var value in (int[])[meshlet.Level, meshlet.Group, meshlet.Source, meshlet.MaterialIndex, meshlet.FirstBone, meshlet.BoneCount]) {
                text.Append(' ').Append(Int(value));
            }

            text.Append('\n');
        }

        foreach (var group in built.Groups) {
            text.Append("group ").Append(Int(group.Level)).Append(' ').Append(Float(group.Error));

            foreach (var child in group.Children) {
                text.Append(' ').Append(Int(child));
            }

            text.Append(" |");

            foreach (var parent in group.Parents) {
                text.Append(' ').Append(Int(parent));
            }

            text.Append('\n');
        }

        Line(text, "vertices", built.Vertices);
        Line(text, "triangles", [..built.Triangles.Select(static corner => (int)corner)]);
        Line(text, "roots", built.Roots);
        text.Append("levels ").Append(Int(built.LevelCount)).Append('\n');
        Line(text, "fallback", built.Fallback);
        Problems(text, MeshletValidator.Validate(built, mesh));

        return text.ToString();
    }

    /// <summary>The seamed strip of <c>MeshSimplifierTests.ASeamIsNeverCollapsedInto</c>, line for line.</summary>
    internal static MeshletBuildInput Strip() {
        var positions = new List<Vector3>();
        var texcoords = new List<Vector2>();
        var indices = new List<int>();

        for (var x = 0; x <= 8; x++) {
            positions.Add(new(x / 8f, 0, 0));
            texcoords.Add(new(x / 8f, 0));
            positions.Add(new(x / 8f, 0, 0.5f));
            texcoords.Add(new(x / 8f, 1));
            positions.Add(new(x / 8f, 0, 0.5f));
            texcoords.Add(new(x / 8f, 0));
            positions.Add(new(x / 8f, 0, 1f));
            texcoords.Add(new(x / 8f, 1));
        }

        for (var x = 0; x < 8; x++) {
            indices.AddRange([x * 4, x * 4 + 1, x * 4 + 4, x * 4 + 4, x * 4 + 1, x * 4 + 5]);
            indices.AddRange([x * 4 + 2, x * 4 + 3, x * 4 + 6, x * 4 + 6, x * 4 + 3, x * 4 + 7]);
        }

        return new() { Positions = [..positions], TexCoords = [..texcoords], Indices = [..indices] };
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
