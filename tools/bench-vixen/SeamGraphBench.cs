// SPDX-License-Identifier: Apache-2.0

using System.Reflection;
using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Geometry;
using Vixen.Geometry.Uv;
using Vixen.Geometry.Uv.Tests;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>SeamGraph.Build</c> on the inputs of <c>benches/SeamGraphBench.sb</c> (#51, #230, #107): the dumbbell of
///     46,080 faces and the dense detail in a large box, on the one thread it has. Internal to the unwrapper's
///     assembly, so reached by reflection.
/// </summary>
[Config(typeof(SlowConfig))]
public class SeamGraphBench {
    static readonly Type Graph = typeof(UvUnwrap).Assembly.GetTypes().Single(static type => type.Name == "SeamGraph");
    static readonly MethodInfo Build = Graph.GetMethod("Build", BindingFlags.Static | BindingFlags.Public)!;
    EditMesh dumbbell = null!;
    EditMesh dense = null!;

    [GlobalSetup]
    public void Setup() {
        dumbbell = ShapeCorpus.Dumbbell(1f, 192, 240);
        dense = new();

        for (var at = 0; at < 8000; at++) {
            var corner = new Vector3(0.09f + at % 100 * 0.0007f, 0.09f + at / 100 * 0.0007f, 0.09f + at % 7 * 0.001f);
            var first = dense.AddPosition(corner);
            dense.AddPosition(corner + new Vector3(0.0005f, 0f, 0f));
            dense.AddPosition(corner + new Vector3(0f, 0.0005f, 0.0002f));
            dense.AddFace([first, first + 1, first + 2]);
        }

        dense.AddFace([
            dense.AddPosition(new(-50f, -50f, 0f)), dense.AddPosition(new(50f, -50f, 0f)),
            dense.AddPosition(new(50f, 50f, 0f)), dense.AddPosition(new(-50f, 50f, 0f))
        ]);
    }

    [Benchmark]
    [Arguments(1)]
    public int SeamGraph(int degree) => ((int[])Read("Links", dumbbell)).Length;

    [Benchmark]
    public int DenseDetailInALargeBox() => (int)Read("FaceCount", dense);

    static object Read(string property, EditMesh mesh) =>
        Graph.GetProperty(property)!.GetValue(Build.Invoke(null, [mesh, new UvSettings()]))!;
}
