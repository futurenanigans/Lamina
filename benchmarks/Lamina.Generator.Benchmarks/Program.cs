using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using Lamina.Generator.Benchmarks;

if (args is ["steps"])
{
    StepReport.Write(Console.Out);

    return;
}

if (args is ["memory"])
{
    MemoryReport.Write(Console.Out);

    return;
}

Job oneRunPerEdit = Job.Default
    .WithStrategy(RunStrategy.Monitoring)
    .WithLaunchCount(1)
    .WithWarmupCount(2)
    .WithIterationCount(10)
    .WithInvocationCount(1)
    .WithUnrollFactor(1)
    .WithEnvironmentVariable("DOTNET_TieredCompilation", "0");

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly)
    .Run(args, args.Contains("--job") ? DefaultConfig.Instance : DefaultConfig.Instance.AddJob(oneRunPerEdit));
