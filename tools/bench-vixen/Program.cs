// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics;
using System.Globalization;
using System.Text;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Reports;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.Emit;

namespace Geometry.BenchVixen;

/// <summary>
///     Runs the benchmarks with BenchmarkDotNet and writes what Compare.sb reads: one row a benchmark,
///     <c>benchmark,median_ns,allocated_bytes,machine,vixen_commit</c>, the benchmark named as on the Sable
///     side without its module (<c>fromTriangles/soup-130k</c> for
///     <c>EditMeshBench.fromTriangles("soup-130k")</c>), the bytes those an operation allocates.
/// </summary>
static class Program {
    static int Main(string[] args) {
        string? vixen = null;
        string? csv = null;
        string? expected = null;
        var machine = "local";
        var rest = new List<string>();

        for (var at = 0; at < args.Length; at++) {
            switch (args[at]) {
                case "--vixen" when at + 1 < args.Length: vixen = args[++at]; break;
                case "--csv" when at + 1 < args.Length: csv = args[++at]; break;
                case "--expected" when at + 1 < args.Length: expected = args[++at]; break;
                case "--machine" when at + 1 < args.Length: machine = args[++at]; break;
                default: rest.Add(args[at]); break;
            }
        }

        if (vixen is null || csv is null) {
            Console.Error.WriteLine("usage: BenchVixen --vixen PATH --csv FILE [--machine NAME] [--expected COMMIT] [BenchmarkDotNet arguments]");
            return 2;
        }

        if (Git(vixen, "rev-parse", "HEAD")?.Trim() is not { } commit
            || Git(vixen, "--no-optional-locks", "status", "--porcelain", "--", "Core") is not { } changed) {
            Console.Error.WriteLine($"bench-vixen: git cannot say which commit {vixen} is, so nothing was run");
            return 1;
        }

        if (expected is not null && commit != expected) {
            Console.Error.WriteLine($"bench-vixen: warning: {vixen} is at {commit}, and tools/bench-vixen/vixen.commit names {expected}");
        }

        if (changed.Length > 0) {
            Console.Error.WriteLine($"bench-vixen: {vixen} has changes under Core/; the baseline is of an unmodified checkout:\n{changed}");
            return 1;
        }

        var summaries = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run([..rest], DefaultConfig.Instance);
        var rows = new SortedDictionary<string, string>(StringComparer.Ordinal);

        foreach (var report in summaries.SelectMany(static summary => summary.Reports)) {
            if (report.ResultStatistics is not { } statistics) {
                Console.Error.WriteLine($"bench-vixen: {report.BenchmarkCase.DisplayInfo} gave no result");
                return 1;
            }

            var name = Name(report);
            var bytes = report.GcStats.GetBytesAllocatedPerOperation(report.BenchmarkCase) ?? 0;

            rows[name] = string.Create(CultureInfo.InvariantCulture, $"{name},{statistics.Median:F1},{bytes},{machine},{commit}");
        }

        if (rows.Count == 0) {
            Console.Error.WriteLine($"bench-vixen: nothing was measured, so {csv} is left as it is");
            return 1;
        }

        var text = new StringBuilder("benchmark,median_ns,allocated_bytes,machine,vixen_commit\n");

        foreach (var row in rows.Values) {
            text.Append(row).Append('\n');
        }

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(csv))!);
        File.WriteAllText(csv, text.ToString());
        Console.WriteLine($"bench-vixen: wrote {rows.Count} benchmarks to {csv}");
        return 0;
    }

    /// <summary>The method, its first letter lowered, then its arguments and parameters, as the Sable name has them.</summary>
    static string Name(BenchmarkReport report) {
        var method = report.BenchmarkCase.Descriptor.WorkloadMethod.Name;
        var values = report.BenchmarkCase.Parameters.Items.Select(static item => item.Value switch {
            bool flag => flag ? "true" : "false",
            var other => Convert.ToString(other, CultureInfo.InvariantCulture) ?? "",
        }).ToList();
        var name = $"{char.ToLowerInvariant(method[0])}{method[1..]}";

        return values.Count == 0 ? name : $"{name}/{string.Join(",", values)}";
    }

    /// <summary>What git prints, or null where it fails; its own message goes to the error stream.</summary>
    static string? Git(string directory, params string[] arguments) {
        var start = new ProcessStartInfo("git") { RedirectStandardOutput = true, WorkingDirectory = directory };

        foreach (var argument in arguments) {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? output : null;
    }
}

/// <summary>
///     The job every class runs in: in process, because BenchmarkDotNet 0.15.8 does not know net11.0 and
///     cannot build a child process for it, with the bytes an operation allocates.
/// </summary>
public class InProcessConfig : ManualConfig {
    /// <summary>
    ///     BenchmarkDotNet gives up on an in-process benchmark after five minutes by default, and ends the whole
    ///     run: Vixen's slowest bakes take longer on a CI runner.
    /// </summary>
    public static readonly InProcessEmitToolchain Toolchain = new(TimeSpan.FromHours(1), logOutput: true);

    public InProcessConfig() {
        AddJob(Job.Default.WithToolchain(InProcessConfig.Toolchain));
        AddDiagnoser(MemoryDiagnoser.Default);
    }
}

/// <summary>
///     For a benchmark that changes its input, which an <c>[IterationSetup]</c> remakes before each
///     invocation: one invocation an iteration, so each finds its input fresh.
/// </summary>
public class PerInvocationConfig : ManualConfig {
    public PerInvocationConfig() {
        AddJob(Job.Default.WithToolchain(InProcessConfig.Toolchain).WithInvocationCount(1).WithUnrollFactor(1));
        AddDiagnoser(MemoryDiagnoser.Default);
    }
}

/// <summary>For a benchmark that takes seconds an operation: one invocation an iteration, one warm-up and five iterations.</summary>
public class SlowConfig : ManualConfig {
    public SlowConfig() {
        AddJob(
            Job.Default.WithToolchain(InProcessConfig.Toolchain)
                .WithInvocationCount(1)
                .WithUnrollFactor(1)
                .WithWarmupCount(1)
                .WithIterationCount(5)
        );
        AddDiagnoser(MemoryDiagnoser.Default);
    }
}
