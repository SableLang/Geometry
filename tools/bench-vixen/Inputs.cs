// SPDX-License-Identifier: Apache-2.0

using Vixen.Core.Mathematics;
using Vixen.Geometry;

namespace Geometry.BenchVixen;

/// <summary>
///     The benchmark inputs of #51, built as <c>Geometry.Testing</c>'s <c>BenchMeshes</c> builds them
///     (<c>src/Testing/BenchMeshes.sb</c>), from parameters, so neither side reads a mesh file. Keep the two
///     in step: a change to one is a change to both.
/// </summary>
static class Inputs {
    /// <summary><c>MeshShapes</c>' sphere at its default size.</summary>
    public static EditMesh Sphere(int sides, int steps) =>
        MeshShapes.Create(ShapeParameters.Default(ShapeKind.Sphere) with { Sides = sides, Steps = steps });

    /// <summary><c>MeshShapes</c>' torus at its default size.</summary>
    public static EditMesh Torus(int sides, int steps) =>
        MeshShapes.Create(ShapeParameters.Default(ShapeKind.Torus) with { Sides = sides, Steps = steps });

    /// <summary>The mesh triangulated and un-indexed: every corner its own position.</summary>
    public static (Vector3[] Positions, int[] Indices) Soup(EditMesh mesh) {
        var triangles = mesh.Triangulate();
        var positions = new Vector3[triangles.Length];
        var indices = new int[triangles.Length];

        for (var corner = 0; corner < triangles.Length; corner++) {
            positions[corner] = mesh.Positions[triangles[corner]];
            indices[corner] = corner;
        }

        return (positions, indices);
    }

    /// <summary>A single star face, its corners alternately on circles of radius 1 and 0.8.</summary>
    public static EditMesh Ngon(int corners) {
        var mesh = new EditMesh();
        var loop = new int[corners];

        for (var corner = 0; corner < corners; corner++) {
            var angle = Math.PI * 2 * corner / corners;
            var radius = corner % 2 == 0 ? 1.0 : 0.8;

            loop[corner] = mesh.AddPosition(new((float)(Math.Cos(angle) * radius), (float)(Math.Sin(angle) * radius), 0f));
        }

        mesh.AddFace(loop);
        return mesh;
    }

    /// <summary>One convex face of so many corners, on the unit circle.</summary>
    public static EditMesh Round(int corners) {
        var mesh = new EditMesh();
        var loop = new int[corners];

        for (var corner = 0; corner < corners; corner++) {
            var angle = Math.PI * 2 * corner / corners;
            loop[corner] = mesh.AddPosition(new((float)Math.Cos(angle), (float)Math.Sin(angle), 0f));
        }

        mesh.AddFace(loop);
        return mesh;
    }

    /// <summary>A flat fan of triangles round the origin, every one meeting at the center.</summary>
    public static (Vector3[] Positions, Vector3[] Normals, Vector2[] TexCoords) Pole(int sides) {
        var positions = new List<Vector3>();
        var texCoords = new List<Vector2>();

        for (var at = 0; at < sides; at++) {
            foreach (var point in (Vector3[])[Vector3.Zero, Rim(at, sides), Rim(at + 1, sides)]) {
                positions.Add(point);
                texCoords.Add(new(0.5f + 0.5f * point.X, 0.5f - 0.5f * point.Y));
            }
        }

        return ([..positions], Enumerable.Repeat(Vector3.UnitZ, sides * 3).ToArray(), [..texCoords]);
    }

    /// <summary>A soup's normals round a center, and texture coordinates projected along z.</summary>
    public static (Vector3[] Normals, Vector2[] TexCoords) TangentSoup(Vector3[] positions, Vector3 centre) {
        var normals = new Vector3[positions.Length];
        var texCoords = new Vector2[positions.Length];

        for (var corner = 0; corner < positions.Length; corner++) {
            normals[corner] = Vector3.Normalize(positions[corner] - centre);
            texCoords[corner] = new(positions[corner].X + 0.5f, positions[corner].Y);
        }

        return (normals, texCoords);
    }

    /// <summary>Box <c>i</c> of a chain at half a unit times <c>(i % 4, i / 4 % 4, i / 16)</c>.</summary>
    public static Vector3[] BoxOffsets(int count) {
        var offsets = new Vector3[count];

        for (var box = 0; box < count; box++) {
            offsets[box] = new Vector3(box % 4, box / 4 % 4, box / 16) * 0.5f;
        }

        return offsets;
    }

    /// <summary>The first <paramref name="count" /> face indices.</summary>
    public static int[] FirstFaces(int count) => Enumerable.Range(0, count).ToArray();

    static Vector3 Rim(int at, int sides) {
        var angle = Math.PI * 2 * (at % sides) / sides;

        return new((float)Math.Cos(angle), (float)Math.Sin(angle), 0f);
    }
}
