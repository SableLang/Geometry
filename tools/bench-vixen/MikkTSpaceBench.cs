// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Geometry;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="MikkTSpace" /> on the inputs of <c>benches/MikkTSpaceBench.sb</c> (#51): the 256
///     sphere's soup and a fan of ten thousand triangles round one vertex.
/// </summary>
[Config(typeof(InProcessConfig))]
public class MikkTSpaceBench {
    (Vector3[] Positions, int[] Indices) soup;
    (Vector3[] Normals, Vector2[] TexCoords) attributes;
    (Vector3[] Positions, Vector3[] Normals, Vector2[] TexCoords) pole;

    [GlobalSetup]
    public void Setup() {
        soup = Inputs.Soup(Inputs.Sphere(256, 256));
        attributes = Inputs.TangentSoup(soup.Positions, new(0f, 0.5f, 0f));
        pole = Inputs.Pole(10_000);
    }

    [Benchmark]
    [Arguments("soup-130k")]
    [Arguments("pole-10k")]
    public int Mikktspace(string input) =>
        input == "soup-130k"
            ? MikkTSpace.Generate(soup.Positions, attributes.Normals, attributes.TexCoords).Length
            : MikkTSpace.Generate(pole.Positions, pole.Normals, pole.TexCoords).Length;
}
