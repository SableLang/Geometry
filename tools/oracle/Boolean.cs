// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;

namespace Geometry.Oracle;

/// <summary>
///     The boolean's oracle (#20): Vixen's <c>MeshBoolean.Apply</c> on 1,000 operand pairs drawn from the
///     property tests' grid by a seeded <c>System.Random(1)</c>, each under all three operations, and
///     <c>MeshBoolean.PlaneCut</c> of every shape at its defaults.
/// </summary>
/// <remarks>
///     <para>
///         <c>boolean/cases.txt</c> lists the cases, one per line, with what Vixen gave summarised:
///         <c>pair NAME OPERATION lsx lsy lsz lax lay laz rsx rsy rsz rax ray raz RESULT</c>, the two
///         boxes as <c>Box(size, at)</c> of <c>MeshBooleanTests.cs</c>, and
///         <c>cut NAME KIND nx ny nz d front|back cap|open RESULT</c>, the shape at
///         <c>ShapeParameters.Default</c> cut by <c>Plane(n, d)</c>. <c>RESULT</c> is <c>none</c>, or the
///         result's signed volume as the tests compute it (over <c>Triangulate()</c>, in F32, in triangle
///         order). The operations are <c>union</c>, <c>difference</c> and <c>intersection</c>.
///     </para>
///     <para>
///         Each result that is not <c>none</c> is a mesh of <see cref="OracleWriter" />'s format named as
///         its case: the pairs' in <c>boolean/pairs-{k}.txt</c>, a hundred pairs to a file, and the cuts'
///         in <c>boolean/cuts.txt</c>. The first hundred pairs are committed; the rest go to the
///         git-ignored large directory, where the nightly test reads them when they are there.
///     </para>
///     <para>
///         The cuts are through the centre of the shape's bounds, along each axis and along
///         <c>Normalize(1, 2, 3)</c>, keeping the back and the front, capped; and along y uncapped.
///     </para>
/// </remarks>
static class Boolean {
    const int Pairs = 1_000;
    const int Committed = 100;
    const int PerFile = 100;

    static readonly (string Name, BooleanOperation Operation)[] Operations = [
        ("union", BooleanOperation.Union),
        ("difference", BooleanOperation.Difference),
        ("intersection", BooleanOperation.Intersection)
    ];

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> large) {
        var cases = new StringBuilder();
        var random = new Random(1);
        OracleWriter? meshes = null;

        cases.Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        for (var pair = 0; pair < Pairs; pair++) {
            if (pair % PerFile == 0) {
                meshes = new OracleWriter(commit);
            }

            var (leftSize, leftAt) = Operand(random);
            var (rightSize, rightAt) = Operand(random);

            foreach (var (name, operation) in Operations) {
                var made = MeshBoolean.Apply(Box(leftSize, leftAt), Box(rightSize, rightAt), operation);
                var label = $"{name}-{pair}";

                cases.Append("pair ").Append(label).Append(' ').Append(name);

                foreach (var value in (Vector3[])[leftSize, leftAt, rightSize, rightAt]) {
                    cases.Append(' ').Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append(' ').Append(Float(value.Z));
                }

                cases.Append(' ').Append(made is null ? "none" : Float(Volume(made))).Append('\n');

                if (made is not null) {
                    meshes!.Mesh(label, made);
                }
            }

            if (pair % PerFile == PerFile - 1) {
                var path = $"boolean/pairs-{pair / PerFile}.txt";

                if (pair < Committed) {
                    files[path] = meshes!.ToString();
                } else {
                    large[path] = meshes!.ToString();
                }
            }
        }

        var cuts = new OracleWriter(commit);

        foreach (var kind in Enum.GetValues<ShapeKind>()) {
            var shape = Name(kind);
            var centre = MeshShapes.Create(kind).Bounds.Center;

            foreach (var (axis, normal) in (ReadOnlySpan<(string, Vector3)>)[("x", Vector3.UnitX), ("y", Vector3.UnitY), ("z", Vector3.UnitZ), ("tilted", Vector3.Normalize(new(1f, 2f, 3f)))]) {
                var plane = new Plane(normal, -Vector3.Dot(normal, centre));

                Cut(cases, cuts, $"{shape}-{axis}-back", kind, plane, false, true);
                Cut(cases, cuts, $"{shape}-{axis}-front", kind, plane, true, true);

                if (axis == "y") {
                    Cut(cases, cuts, $"{shape}-{axis}-open", kind, plane, false, false);
                }
            }
        }

        files["boolean/cases.txt"] = cases.ToString();
        files["boolean/cuts.txt"] = cuts.ToString();

        // The deep tree's case: two 256-sided cylinders, whose trees are chains of a node per face, each
        // operation. Their meshes are large, so they go with the large files.
        var deep = new OracleWriter(commit);
        var cylinder = MeshShapes.Create(new ShapeParameters { Kind = ShapeKind.Cylinder, Size = new(2f, 2f, 2f), Sides = 256, Steps = 1 });

        foreach (var (name, operation) in Operations) {
            var made = MeshBoolean.Apply(cylinder, cylinder, operation, Matrix4x4.FromTranslation(new(0.5f, 0.5f, 0.25f)));

            if (made is not null) {
                deep.Mesh($"{name}-deep", made);
            }
        }

        large["boolean/deep.txt"] = deep.ToString();
    }

    static void Cut(StringBuilder cases, OracleWriter cuts, string label, ShapeKind kind, Plane plane, bool keepFront, bool cap) {
        var made = MeshBoolean.PlaneCut(MeshShapes.Create(kind), plane, keepFront, cap);

        cases.Append("cut ").Append(label).Append(' ').Append(Name(kind));
        cases.Append(' ').Append(Float(plane.Normal.X)).Append(' ').Append(Float(plane.Normal.Y)).Append(' ').Append(Float(plane.Normal.Z));
        cases.Append(' ').Append(Float(plane.D));
        cases.Append(keepFront ? " front" : " back").Append(cap ? " cap" : " open");
        cases.Append(' ').Append(made is null ? "none" : Float(Volume(made))).Append('\n');

        if (made is not null) {
            cuts.Mesh(label, made);
        }
    }

    /// <summary><c>Operand(4)</c> of <c>MeshBooleanPropertyTests.cs</c>, drawn from a seeded <c>Random</c>.</summary>
    static (Vector3 Size, Vector3 At) Operand(Random random) {
        var size = new Vector3(random.Next(1, 7) * 0.5f, random.Next(1, 7) * 0.5f, random.Next(1, 7) * 0.5f);
        var at = new Vector3(random.Next(-4, 5) * 0.5f, random.Next(-4, 5) * 0.5f, random.Next(-4, 5) * 0.5f);

        return (size, at);
    }

    /// <summary><c>Box(size, at)</c> of <c>MeshBooleanTests.cs</c>.</summary>
    static EditMesh Box(Vector3 size, Vector3 at) {
        var mesh = MeshShapes.Create(new ShapeParameters { Kind = ShapeKind.Box, Size = size });

        if (at != default) {
            for (var position = 0; position < mesh.PositionCount; position++) {
                mesh.MovePosition(position, mesh.Positions[position] + at);
            }
        }

        return mesh;
    }

    /// <summary><c>Volume</c> of <c>MeshBooleanPropertyTests.cs</c>.</summary>
    static float Volume(EditMesh mesh) {
        var triangles = mesh.Triangulate();
        var total = 0f;

        for (var index = 0; index + 2 < triangles.Length; index += 3) {
            var a = mesh.Positions[triangles[index]];
            var b = mesh.Positions[triangles[index + 1]];
            var c = mesh.Positions[triangles[index + 2]];

            total += Vector3.Dot(a, Vector3.Cross(b, c)) / 6f;
        }

        return total;
    }

    static string Name(ShapeKind kind) =>
        string.Concat(kind.ToString().Select(static (c, at) => at > 0 && char.IsUpper(c) ? "-" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);
}
