// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Geometry;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="MeshSelection" /> on the input of <c>benches/MeshSelectionBench.sb</c> (#51, #89): every
///     edge of a disc of triangles round one position, grown, and shrunk on a selection made anew outside the time.
/// </summary>
[Config(typeof(SlowConfig))]
public class MeshSelectionBench {
    EditMesh disc = null!;
    MeshSelection selection = null!;

    [GlobalSetup]
    public void Setup() {
        const int sides = 8000;
        disc = new();
        disc.AddPosition(Vector3.Zero);

        for (var side = 0; side < sides; side++) {
            var angle = (float)side / sides * MathF.Tau;
            disc.AddPosition(new(MathF.Cos(angle), 0f, MathF.Sin(angle)));
        }

        for (var side = 0; side < sides; side++) {
            disc.AddFace([0, 1 + (side + 1) % sides, 1 + side]);
        }

        EveryEdge();
    }

    [IterationSetup]
    public void EveryEdge() {
        selection = new();
        selection.Convert(disc, MeshElementKind.Edge);
        selection.All(disc);
    }

    [Benchmark]
    [Arguments("disc-8000")]
    public int GrowEdges(string input) {
        selection.Grow(disc);
        return selection.Count;
    }

    [Benchmark]
    [Arguments("disc-8000")]
    public int ShrinkEdges(string input) {
        selection.Shrink(disc);
        return selection.Count;
    }
}
