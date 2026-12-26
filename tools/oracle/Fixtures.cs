// SPDX-License-Identifier: Apache-2.0

using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Rendering.VirtualGeometry;

namespace Geometry.Oracle;

/// <summary>
///     The fixtures Vixen keeps private inside its test classes, copied here line for line because they
///     cannot be compiled on their own (their files need xUnit). `TestShapes.cs` and `MikkFixtures.cs`
///     are compiled from the Vixen checkout instead. A mesh more than one exporter uses is here too, and nowhere else.
/// </summary>
static class Fixtures {
    /// <summary><c>EditMeshTests.CubeSoup</c> (<c>EditMeshTests.cs:53</c>).</summary>
    public static (Vector3[] Positions, int[] Indices) CubeSoup(float size = 1f) {
        var half = size * 0.5f;

        List<Vector3> positions = [];
        List<int> indices = [];

        Face(Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitY);
        Face(-Vector3.UnitX, Vector3.UnitZ, Vector3.UnitY);
        Face(Vector3.UnitY, Vector3.UnitX, -Vector3.UnitZ);
        Face(-Vector3.UnitY, Vector3.UnitX, Vector3.UnitZ);
        Face(Vector3.UnitZ, Vector3.UnitX, Vector3.UnitY);
        Face(-Vector3.UnitZ, -Vector3.UnitX, Vector3.UnitY);

        return ([..positions], [..indices]);

        void Face(Vector3 normal, Vector3 right, Vector3 up) {
            var origin = normal * half;
            var start = positions.Count;

            positions.Add(origin - right * half - up * half);
            positions.Add(origin + right * half - up * half);
            positions.Add(origin + right * half + up * half);
            positions.Add(origin - right * half + up * half);

            indices.AddRange([start, start + 1, start + 2, start, start + 2, start + 3]);
        }
    }

    /// <summary>
    ///     The soup <c>MeshGroupSourceTests.Faceted</c> (<c>MeshGroupSourceTests.cs:142</c>) welds, before
    ///     it calls <c>FromTriangles</c>.
    /// </summary>
    public static (Vector3[] Positions, int[] Indices) FacetedSoup(int around, int up, float roughness = 0.02f) {
        var positions = new List<Vector3>();
        var indices = new List<int>();

        for (var ring = 0; ring <= up; ring++) {
            var phi = MathF.PI * 0.5f * ring / up;

            for (var step = 0; step < around; step++) {
                var theta = MathF.Tau * step / around;
                var noise = unchecked((ring * 73856093) ^ (step * 19349663) ^ ((ring + step) * 83492791)) & 0xFFFF;
                var rough = 1f + roughness * noise / 0xFFFF;

                positions.Add(
                    rough
                    * new Vector3(
                        MathF.Cos(theta) * MathF.Cos(phi),
                        MathF.Sin(phi),
                        MathF.Sin(theta) * MathF.Cos(phi)
                    )
                );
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

        return ([..positions], [..indices]);
    }

    /// <summary>How many smoothing groups <see cref="Smoothed" /> deals out.</summary>
    public const int SmoothingGroups = 3;

    /// <summary>
    ///     A mesh with its faces in smoothing groups 1, 2, 3, 1, ... in their order, so that a verb which loses a
    ///     face's group gives another mesh (#284).
    /// </summary>
    public static EditMesh Smoothed(EditMesh mesh) {
        for (var face = 0; face < mesh.FaceCount; face++) {
            mesh.SetSmoothing(face, face % SmoothingGroups + 1);
        }

        return mesh;
    }

    /// <summary>
    ///     <see cref="FacetedSoup" /> welded: <c>UvFacetedGroupTests.Faceted</c>, and <c>FacetedSurfaceTests.Dome</c>
    ///     with its roughness.
    /// </summary>
    public static EditMesh Faceted(int around, int up, float roughness = 0.02f) {
        var (positions, indices) = FacetedSoup(around, up, roughness);

        return EditMesh.FromTriangles(positions, indices);
    }

    /// <summary>The soup <c>MeshGroupSourceTests.Flat</c> (<c>MeshGroupSourceTests.cs:180</c>) welds.</summary>
    public static (Vector3[] Positions, int[] Indices) FlatSoup(int across, int along) {
        var positions = new List<Vector3>();
        var indices = new List<int>();

        for (var row = 0; row <= along; row++) {
            for (var column = 0; column <= across; column++) {
                positions.Add(new((float)column / across, 0f, (float)row / along));
            }
        }

        for (var row = 0; row < along; row++) {
            for (var column = 0; column < across; column++) {
                var low = row * (across + 1) + column;
                var high = low + across + 1;

                indices.AddRange([low, high, high + 1]);
                indices.AddRange([low, high + 1, low + 1]);
            }
        }

        return ([..positions], [..indices]);
    }

    /// <summary>The strip of <c>MeshSimplifierTests.ASeamIsNeverCollapsedInto</c>, line for line.</summary>
    public static MeshletBuildInput Strip() {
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

    /// <summary>
    ///     An open cylinder of unit radius round y, <paramref name="sides" /> quads round and
    ///     <paramref name="rings" /> along, with a UV seam: each ring has <c>sides + 1</c> vertices, the
    ///     last a copy of the first's position (the same floats) at u = 1 rather than 0. New for #22; the
    ///     positions are written to the file, so the Sable test reads them rather than rebuilding them.
    /// </summary>
    public static MeshletBuildInput Cylinder(int sides, int rings) {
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
}
