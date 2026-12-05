// SPDX-License-Identifier: Apache-2.0

using System.Globalization;
using System.Text;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Tests;

namespace Geometry.Oracle;

/// <summary>
///     <c>MeshSurfaces</c> (#19) on the oracle's meshes: each projection, the transform, the fit, auto-smooth
///     at four angles and the corner normals.
/// </summary>
/// <remarks>
///     <para>
///         The inputs are the meshes already in <c>tests/data</c>, read back by the Sable test from there:
///         every shape at its defaults as built (<c>shapes/{kind}.txt</c>, mesh <c>shape</c>) and as welded
///         from its triangles (mesh <c>welded</c>), Vixen's <c>TestShapes</c> (<c>test-shapes/</c>) and the
///         welded Awkward soup of seed 7 (<c>welds/mikk-awkward-7.txt</c>, mesh <c>welded</c>), for its
///         fins and doubled triangles. One file each, <c>surfaces/{name}.txt</c>, in <c>OracleData</c>'s
///         format; every case starts from a fresh copy of the input.
///     </para>
///     <para>
///         The coordinates, each a <c>soup</c> of <c>texcoord</c> records only: <c>world</c> (all faces,
///         the defaults), <c>world-moved</c> (World through <see cref="Moved" />, a turn with a scale that
///         differs by axis and a translation), <c>box-half</c> (Box, scale 0.5), <c>box-subset</c> (Box,
///         scale 3, faces <c>[2, 0, 2, -1, 1000000]</c>), <c>planar-tilted</c> (Planar, axis (1, 2, −3),
///         scale 1.5), <c>planar-zero</c> (Planar, zero axis, scale 1e-7, read as 1); then, after
///         <c>world</c>, <c>transformed</c> (all faces, offset (0.25, −0.5), rotation 0.7, scale (2, 0.5)),
///         <c>transformed-zero</c> (faces <c>[1, 0]</c>, rotation −1.3, scale (0, 3)) and <c>fitted</c>
///         (all faces).
///     </para>
///     <para>
///         The shading, each a <c>mesh</c> of <c>face group smoothing corners...</c> and one <c>normal</c>
///         per corner from <c>Normals</c>: <c>flat</c> (as built), and <c>smoothed</c>,
///         <c>smoothed-wide</c>, <c>smoothed-all</c> and <c>smoothed-none</c> after <c>AutoSmooth</c> at
///         its default, 1.2, 4 (clamped to π) and −1 (clamped to 0) radians.
///     </para>
///     <para>
///         The sphere, capsule, torus and pipe and the Awkward soup are large, so theirs go to the sweep, which is not
///         committed and which the Sable test's nightly tier reads when it is there.
///     </para>
/// </remarks>
static class Surfaces {
    static readonly HashSet<ShapeKind> Large = [ShapeKind.Sphere, ShapeKind.Capsule, ShapeKind.Torus, ShapeKind.Pipe];

    /// <summary>Rows (0.6, 0, −0.8), (0, 1.5, 0), (1.6, 0, 1.2), translation (3, −1, 7): written out, so no trigonometry differs.</summary>
    static readonly Matrix4x4 Moved = new(0.6f, 0f, -0.8f, 0f, 0f, 1.5f, 0f, 0f, 1.6f, 0f, 1.2f, 0f, 3f, -1f, 7f, 1f);

    public static void Export(string commit, SortedDictionary<string, string> files, SortedDictionary<string, string> sweep) {
        foreach (var kind in Enum.GetValues<ShapeKind>()) {
            var name = string.Concat(kind.ToString().Select(static (c, at) => at > 0 && char.IsUpper(c) ? "-" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
            var into = Large.Contains(kind) ? sweep : files;

            into[$"surfaces/{name}.txt"] = Run(commit, () => MeshShapes.Create(kind));
            into[$"surfaces/{name}-welded.txt"] = Run(commit, () => {
                var shape = MeshShapes.Create(kind);
                return EditMesh.FromTriangles(shape.Positions, shape.Triangulate());
            });
        }

        files["surfaces/tube-8-3.txt"] = Run(commit, static () => TestShapes.Tube());
        files["surfaces/grid-3-3.txt"] = Run(commit, static () => TestShapes.Grid());
        files["surfaces/box-1.txt"] = Run(commit, static () => TestShapes.Box());

        var awkward = MikkFixtures.All.Single(static soup => soup.Name == "awkward-7");

        sweep["surfaces/mikk-awkward-7.txt"] = Run(commit, () => EditMesh.FromTriangles(awkward.Positions, [..Enumerable.Range(0, awkward.Positions.Length)]));
    }

    static string Run(string commit, Func<EditMesh> make) {
        var text = new StringBuilder();

        text.Append("# Vixen ").Append(commit).Append(": written by tools/oracle; regenerate, do not edit.\n");

        Coordinates(text, "world", make(), static mesh => MeshSurfaces.Project(mesh, null));
        Coordinates(text, "world-moved", make(), static mesh => MeshSurfaces.Project(mesh, null, UvProjection.World, toWorld: Moved));
        Coordinates(text, "box-half", make(), static mesh => MeshSurfaces.Project(mesh, null, UvProjection.Box, 0.5f));
        Coordinates(text, "box-subset", make(), static mesh => MeshSurfaces.Project(mesh, [2, 0, 2, -1, 1000000], UvProjection.Box, 3f));
        Coordinates(text, "planar-tilted", make(), static mesh => MeshSurfaces.Project(mesh, null, UvProjection.Planar, 1.5f, axis: new(1f, 2f, -3f)));
        Coordinates(text, "planar-zero", make(), static mesh => MeshSurfaces.Project(mesh, null, UvProjection.Planar, 1e-7f));

        Coordinates(text, "transformed", make(), static mesh => {
            MeshSurfaces.Project(mesh, null);
            MeshSurfaces.Transform(mesh, null, new(0.25f, -0.5f), 0.7f, new(2f, 0.5f));
        });

        Coordinates(text, "transformed-zero", make(), static mesh => {
            MeshSurfaces.Project(mesh, null);
            MeshSurfaces.Transform(mesh, [1, 0], rotation: -1.3f, scale: new(0f, 3f));
        });

        Coordinates(text, "fitted", make(), static mesh => {
            MeshSurfaces.Project(mesh, null);
            MeshSurfaces.Fit(mesh, null);
        });

        Shading(text, "flat", make(), null);
        Shading(text, "smoothed", make(), MeshSurfaces.DefaultSmoothingAngle);
        Shading(text, "smoothed-wide", make(), 1.2f);
        Shading(text, "smoothed-all", make(), 4f);
        Shading(text, "smoothed-none", make(), -1f);

        return text.ToString();
    }

    static void Coordinates(StringBuilder text, string name, EditMesh mesh, Action<EditMesh> run) {
        run(mesh);
        text.Append("soup ").Append(name).Append('\n');

        foreach (var value in mesh.TexCoords) {
            text.Append("texcoord ").Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append('\n');
        }
    }

    static void Shading(StringBuilder text, string name, EditMesh mesh, float? angle) {
        if (angle is { } radians) {
            MeshSurfaces.AutoSmooth(mesh, radians);
        }

        text.Append("mesh ").Append(name).Append('\n');

        for (var at = 0; at < mesh.FaceCount; at++) {
            var face = mesh.Faces[at];

            text.Append("face ").Append(Int(face.Group)).Append(' ').Append(Int(face.Smoothing));

            foreach (var corner in mesh.CornersOf(at)) {
                text.Append(' ').Append(Int(corner));
            }

            text.Append('\n');
        }

        foreach (var value in MeshSurfaces.Normals(mesh)) {
            text.Append("normal ").Append(Float(value.X)).Append(' ').Append(Float(value.Y)).Append(' ').Append(Float(value.Z)).Append('\n');
        }
    }

    static string Float(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);
}
