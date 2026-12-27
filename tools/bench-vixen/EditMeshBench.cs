// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Mathematics;
using Vixen.Geometry;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <see cref="EditMesh" /> on the inputs of <c>benches/EditMeshBench.sb</c> (#51): welding a soup,
///     ear clipping and the report. The rebuild, which needs a fresh mesh each time, is
///     <see cref="EditMeshRebuildBench" />.
/// </summary>
[Config(typeof(InProcessConfig))]
public class EditMeshBench {
    EditMesh sphere = null!;
    (Vector3[] Positions, int[] Indices) soup;
    (Vector3[] Positions, int[] Indices) faceted;
    EditMesh ngon = null!;
    EditMesh round = null!;

    [GlobalSetup]
    public void Setup() {
        sphere = Inputs.Sphere(256, 256);
        soup = Inputs.Soup(sphere);
        faceted = Oracle.Fixtures.FacetedSoup(128, 128);
        ngon = Inputs.Ngon(1024);
        round = Inputs.Round(16000);
    }

    [Benchmark]
    [Arguments("soup-130k")]
    [Arguments("faceted-128")]
    public int FromTriangles(string input) {
        var made = input == "soup-130k" ? soup : faceted;

        return EditMesh.FromTriangles(made.Positions, made.Indices).FaceCount;
    }

    [Benchmark]
    [Arguments("sphere-256")]
    [Arguments("ngon-1024")]
    [Arguments("round-16k")]
    public int Triangulate(string input) => (input == "sphere-256" ? sphere : input == "round-16k" ? round : ngon).Triangulate().Length;

    [Benchmark]
    [Arguments("sphere-256")]
    public bool Validate(string input) => sphere.Validate().IsSolid;
}

/// <summary>
///     The first edges asked for after a topology change: a fresh copy of the sphere before each
///     invocation, made outside the time, as <c>Bencher.iterate(setup:)</c> makes it on the Sable side.
/// </summary>
[Config(typeof(PerInvocationConfig))]
public class EditMeshRebuildBench {
    EditMesh sphere = null!;
    EditMesh copy = null!;

    [GlobalSetup]
    public void Setup() => sphere = Inputs.Sphere(256, 256);

    [IterationSetup]
    public void Copy() => copy = new(sphere);

    [Benchmark]
    [Arguments("sphere-256")]
    public int Rebuild(string input) => copy.Edges.Count;
}
