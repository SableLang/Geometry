// SPDX-License-Identifier: Apache-2.0

using BenchmarkDotNet.Attributes;
using Vixen.Core.Threading;
using Vixen.Geometry.Uv;
using Vixen.Geometry.Uv.Tests;

namespace Geometry.BenchVixen;

/// <summary>
///     Vixen's <c>UvUnwrap.Pack</c> on the inputs of <c>benches/UvPackBench.sb</c> (#26, #52): 422 islands of its tests'
///     <c>IslandCorpus</c> at 2048 texels at each quality, and 3,000 at 1024 with a core of 256, with no scheduler; and
///     the irregular one on a scheduler of every worker.
/// </summary>
[Config(typeof(InProcessConfig))]
public class UvPackBench {
    readonly UvIsland[] some = IslandCorpus.Trellis(422);
    readonly UvIsland[] many = IslandCorpus.Trellis(3000, 0x5150u);
    JobScheduler? scheduler;

    [GlobalSetup]
    public void Setup() => scheduler = new();

    [GlobalCleanup]
    public void Cleanup() => scheduler?.Dispose();

    [Benchmark]
    [Arguments("rectangle")]
    [Arguments("irregular")]
    [Arguments("super-patch")]
    [Arguments("irregular-parallel")]
    [Arguments("tail")]
    public int Pack(string input) {
        var quality = input switch {
            "rectangle" => PackQuality.Rectangle,
            "super-patch" => PackQuality.SuperPatch,
            _ => PackQuality.Irregular
        };
        var (islands, settings) = input == "tail"
            ? (many, new PackSettings { Resolution = 1024, Margin = 2, CoreLimit = 256 })
            : (some, new PackSettings { Resolution = 2048, Quality = quality });

        return UvUnwrap.Pack(islands, settings, input == "irregular-parallel" ? scheduler : null, out _).Count;
    }
}
