// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Tests;

namespace Geometry.Oracle;

/// <summary>
///     Runs Vixen's <c>Vixen.Geometry</c> on the fixed inputs of #12 and writes them, and what Vixen made
///     of them, under the output directory. Nothing here is random or timed, so two runs on the same Vixen
///     commit write the same bytes.
/// </summary>
static class Program {
    // What of the checkout the project compiles or references, and what those are built with.
    static readonly string[] Read = [
        "Core", "Editor", "Benchmarks", "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "global.json",
        "nuget.config"
    ];

    static int Main(string[] args) {
        string? vixen = null;
        string? output = null;
        string? large = null;

        for (var at = 0; at + 1 < args.Length; at += 2) {
            switch (args[at]) {
                case "--vixen": vixen = args[at + 1]; break;
                case "--out": output = args[at + 1]; break;
                case "--large": large = args[at + 1]; break;
                default: return Usage();
            }
        }

        if (vixen is null || output is null || large is null || args.Length % 2 != 0) {
            return Usage();
        }

        var commit = Git(vixen, "rev-parse", "HEAD").Trim();
        var changed = Git(vixen, ["--no-optional-locks", "status", "--porcelain", "--", ..Read]);

        if (changed.Length > 0) {
            Console.Error.WriteLine($"oracle: {vixen} has changes in what is read of it ({string.Join(", ", Read)}); the oracle is an unmodified checkout:\n{changed}");
            return 1;
        }

        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var sweep = new SortedDictionary<string, string>(StringComparer.Ordinal);

        Shapes(commit, files, sweep);
        Welds(commit, files);
        Mikk(commit, vixen, files);
        MikkTangents.Export(commit, files);
        TestMeshes(commit, files);
        Simplifier.Export(commit, files);
        TopologyWalks.Export(commit, files);
        Clusters.Export(commit, files);
        ClusterDag.Export(commit, files, sweep);
        ClusterCut.Export(commit, files);
        DistanceFields.Export(commit, files);
        Boolean.Export(commit, files, sweep);
        Operations.Export(commit, files, sweep);
        Surfaces.Export(commit, files, sweep);
        Cleanup.Export(commit, files, sweep);
        Remeshing.Export(commit, files, sweep);
        Navigation.Export(commit, files, sweep);
        Conditioning.Export(commit, files, sweep);
        Baking.Export(commit, files, sweep);
        Encoding.Export(commit, files, sweep);
        Bakes.Export(commit, files, sweep);
        Occlusion.Export(commit, files, sweep);
        Features.Export(commit, files, sweep);
        Fields.Export(commit, files, sweep);
        Transfer.Export(commit, files);
        Layouts.Export(commit, files, sweep);
        Uv.Export(commit, files, sweep);
        UvCharts.Export(commit, files, sweep);
        Packs.Export(commit, files, sweep);
        UvAll.Export(commit, files);
        Quantizations.Export(commit, files, sweep);
        Extractions.Export(commit, files, sweep);
        Remeshes.Export(commit, files);
        Atlases.Export(commit, files);
        Ids.Export(commit, files);

        Write(output, files);
        Write(large, sweep);
        Console.WriteLine($"oracle: wrote {files.Count} files to {output} and {sweep.Count} to {large}, from Vixen {commit}");
        return 0;
    }

    static void Write(string directory, SortedDictionary<string, string> files) {
        foreach (var stale in Stale(directory, files)) {
            Console.WriteLine($"oracle: removed {stale}, which is no longer written");
            File.Delete(Path.Combine(directory, stale));
        }

        foreach (var (path, text) in files) {
            var full = Path.Combine(directory, path);

            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, path == "mikk/known-values.txt" ? text : Ended(text));
        }
    }

    // The files under a directory that an export wrote, by their first line, and this one does not: one of a case
    // that was renamed or dropped, or that is now in the other directory. A file without that line, as
    // `clusters/golden.txt`, is someone else's.
    static string[] Stale(string directory, SortedDictionary<string, string> files) {
        if (!Directory.Exists(directory)) {
            return [];
        }

        return [
            ..Directory.EnumerateFiles(directory, "*.txt", SearchOption.AllDirectories)
                .Select(full => Path.GetRelativePath(directory, full).Replace(Path.DirectorySeparatorChar, '/'))
                .Where(path => !files.ContainsKey(path))
                .Where(path => File.ReadLines(Path.Combine(directory, path)).FirstOrDefault() is { } first
                    && first.StartsWith("# Vixen ", StringComparison.Ordinal) && first.Contains(": written by tools/oracle;", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal)
        ];
    }

    // The text with `end N` after it, N the number of its records (every line but the blank ones and the
    // comments), by which a reader knows a file cut short.
    static string Ended(string text) {
        if (!text.EndsWith('\n')) {
            text += "\n";
        }

        var records = text.Split('\n').Count(line => line.Length > 0 && line[0] != '#');
        return FormattableString.Invariant($"{text}end {records}\n");
    }

    static int Usage() {
        Console.Error.WriteLine("usage: Oracle --vixen PATH --out DIRECTORY --large DIRECTORY");
        return 2;
    }

    /// <summary>
    ///     Every <see cref="ShapeKind" /> at its defaults (#14, #16): the shape, its triangulation as a
    ///     soup with the weld's remap, and the mesh <c>FromTriangles</c> welds back from it. Then the clamp
    ///     sweep (#16): the default size scaled by 1e-3 and 1e3, and 3, 16 and 256 sides. The sweep is
    ///     1.9 MB, so it goes to <paramref name="sweep" />, which is written where nothing is committed.
    /// </summary>
    static void Shapes(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        foreach (var kind in Enum.GetValues<ShapeKind>()) {
            var name = Name(kind);
            var shape = MeshShapes.Create(kind);
            var triangles = shape.Triangulate();
            var writer = new OracleWriter(commit);

            writer.Mesh("shape", shape);
            writer.Soup("triangles", shape.Positions, triangles, remap: Weld(shape.Positions, EditMesh.DefaultWeldTolerance));
            writer.Mesh("welded", EditMesh.FromTriangles(shape.Positions, triangles));
            files[$"shapes/{name}.txt"] = writer.ToString();

            var defaults = ShapeParameters.Default(kind);

            foreach (var scale in (float[])[1e-3f, 1e3f]) {
                var scaled = new OracleWriter(commit);

                scaled.Mesh("shape", MeshShapes.Create(defaults with { Size = defaults.Size * scale }));
                sweep[$"shapes/{name}-size-{scale.ToString("R", CultureInfo.InvariantCulture)}.txt"] = scaled.ToString();
            }

            foreach (var sides in (int[])[3, 16, 256]) {
                var divided = new OracleWriter(commit);

                divided.Mesh("shape", MeshShapes.Create(defaults with { Sides = sides }));
                sweep[$"shapes/{name}-sides-{sides}.txt"] = divided.ToString();
            }
        }
    }

    /// <summary>
    ///     <c>FromTriangles</c> of the soups (#14): the soup with the weld's remap, and the mesh welded
    ///     from it.
    /// </summary>
    static void Welds(string commit, SortedDictionary<string, string> files) {
        void Weld(string name, Vector3[] positions, int[] indices) {
            var writer = new OracleWriter(commit);

            writer.Soup("soup", positions, indices, remap: Program.Weld(positions, EditMesh.DefaultWeldTolerance));
            writer.Mesh("welded", EditMesh.FromTriangles(positions, indices));
            files[$"welds/{name}.txt"] = writer.ToString();
        }

        var cube = Fixtures.CubeSoup();
        var faceted = Fixtures.FacetedSoup(16, 16);
        var flat = Fixtures.FlatSoup(8, 8);

        Weld("cube-soup", cube.Positions, cube.Indices);
        Weld("faceted-16-16", faceted.Positions, faceted.Indices);
        Weld("flat-8-8", flat.Positions, flat.Indices);

        foreach (var soup in MikkFixtures.All) {
            Weld($"mikk-{soup.Name}", soup.Positions, [..Enumerable.Range(0, soup.Positions.Length)]);
        }
    }

    /// <summary>
    ///     Every Mikk soup with its layers (#21) — the Awkward ones because .NET's <c>Random</c> made them,
    ///     the rest so the Sable ports of them can be checked — and the known tangents, copied.
    /// </summary>
    static void Mikk(string commit, string vixen, SortedDictionary<string, string> files) {
        foreach (var soup in MikkFixtures.All) {
            var writer = new OracleWriter(commit);

            writer.Soup(soup.Name, soup.Positions, [..Enumerable.Range(0, soup.Positions.Length)], soup.Normals, soup.TexCoords);
            files[$"mikk/{soup.Name}.txt"] = writer.ToString();
        }

        files["mikk/known-values.txt"] = File.ReadAllText(Path.Combine(vixen, "Core", "Vixen.Geometry.Tests", "MikkTSpaceKnownValues.txt"));
    }

    /// <summary>The quad test meshes of <c>TestShapes.cs</c>, so the Sable ports of them can be checked.</summary>
    static void TestMeshes(string commit, SortedDictionary<string, string> files) {
        void Write(string name, EditMesh mesh) {
            var writer = new OracleWriter(commit);

            writer.Mesh(name, mesh);
            files[$"test-shapes/{name}.txt"] = writer.ToString();
        }

        Write("tube-8-3", TestShapes.Tube());
        Write("grid-3-3", TestShapes.Grid());
        Write("box-1", TestShapes.Box());
    }

    /// <summary><c>ShapeKind.DoorFrame</c> is <c>door-frame</c>.</summary>
    static string Name(ShapeKind kind) =>
        string.Concat(kind.ToString().Select(static (c, at) => at > 0 && char.IsUpper(c) ? "-" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));

    /// <summary>The weld's remap, which <c>FromTriangles</c> keeps to itself.</summary>
    static int[] Weld(ReadOnlySpan<Vector3> source, float tolerance) => WeldOf(null, source, tolerance, []);

    // ⚠ EditMesh.Weld is private; this reads it without changing Vixen.
    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "Weld")]
    static extern int[] WeldOf(EditMesh? owner, ReadOnlySpan<Vector3> source, float tolerance, List<Vector3> into);

    static string Git(string directory, params string[] arguments) {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, UseShellExecute = false };

        start.ArgumentList.Add("-C");
        start.ArgumentList.Add(directory);

        foreach (var argument in arguments) {
            start.ArgumentList.Add(argument);
        }

        using var git = Process.Start(start)!;
        var text = git.StandardOutput.ReadToEnd();

        git.WaitForExit();

        if (git.ExitCode != 0) {
            throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed in {directory}");
        }

        return text;
    }
}
