// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Geometry;
using Vixen.Geometry.Remeshing;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="AttributeTransfer" /> on the inputs of <c>benches/AttributeTransferBench.sb</c> (#34, #53).
///     It is on one thread and takes no number of them, so it is held to both of the Sable side's.
/// </summary>
[Config(typeof(InProcessConfig))]
public class AttributeTransferBench {
    EditMesh source = null!, million = null!, onto2k = null!, onto9k = null!, onto37k = null!, onto50k = null!;
    SourceAttributes attributes = null!, ofMillion = null!;

    [GlobalSetup]
    public void Setup() {
        source = Inputs.Sphere(96, 96);
        attributes = new() { Weights = Ramp(source, 2f) };
        million = Inputs.Sphere(1024, 512);
        ofMillion = new() { Weights = Ramp(million, 2f) };
        onto2k = Inputs.Sphere(48, 48);
        onto9k = Inputs.Sphere(96, 96);
        onto37k = Inputs.Sphere(192, 192);
        onto50k = Inputs.Sphere(224, 224);
    }

    [Benchmark]
    [Arguments(1)]
    [Arguments(0)]
    public int TransferOnto2k(int threads) => Transferred(source, attributes, onto2k);

    [Benchmark]
    [Arguments(1)]
    [Arguments(0)]
    public int TransferOnto9k(int threads) => Transferred(source, attributes, onto9k);

    [Benchmark]
    [Arguments(1)]
    [Arguments(0)]
    public int TransferOnto37k(int threads) => Transferred(source, attributes, onto37k);

    [Benchmark]
    [Arguments(1)]
    [Arguments(0)]
    public int TransferAMillionOnto50k(int threads) => Transferred(million, ofMillion, onto50k);

    static int Transferred(EditMesh source, SourceAttributes attributes, EditMesh target) =>
        AttributeTransfer.Transfer(source, attributes, target, new()).SmoothingGroups;

    // TransferFixtures.Ramp, of its tests: two bones by x, the larger first.
    static SkinBinding Ramp(EditMesh mesh, float size) {
        var influences = new SkinInfluence[mesh.PositionCount * 4];

        for (var vertex = 0; vertex < mesh.PositionCount; vertex++) {
            var t = Math.Clamp(mesh.Positions[vertex].X / size + 0.5f, 0f, 1f);

            influences[vertex * 4] = t >= 0.5f ? new(1, t) : new(0, 1f - t);
            influences[vertex * 4 + 1] = t >= 0.5f ? new(0, 1f - t) : new(1, t);
        }

        return new() { Influences = influences, Stride = 4 };
    }
}
