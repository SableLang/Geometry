// SPDX-License-Identifier: Apache-2.0

using Vixen.Core.Mathematics;

namespace Geometry.Oracle;

/// <summary>
///     The fixtures Vixen keeps private inside its test classes, copied here line for line because they
///     cannot be compiled on their own (their files need xUnit). `TestShapes.cs` and `MikkFixtures.cs`
///     are compiled from the Vixen checkout instead.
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
    public static (Vector3[] Positions, int[] Indices) FacetedSoup(int around, int up) {
        var positions = new List<Vector3>();
        var indices = new List<int>();

        for (var ring = 0; ring <= up; ring++) {
            var phi = MathF.PI * 0.5f * ring / up;

            for (var step = 0; step < around; step++) {
                var theta = MathF.Tau * step / around;
                var noise = unchecked((ring * 73856093) ^ (step * 19349663) ^ ((ring + step) * 83492791)) & 0xFFFF;
                var rough = 1f + 0.02f * noise / 0xFFFF;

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
}
