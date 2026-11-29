using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;
using Microsoft.Extensions.DependencyInjection;
using Lamina.Benchmarks.Handlers;

namespace Lamina.Benchmarks;

[MemoryDiagnoser]
public class Registration
{
    [GlobalSetup]
    public void RequireEquivalence()
    {
        Equivalence.Require(nameof(Scrutor), new ServiceCollection().AddPlainWithScrutor(), typeof(IHandler<>), decorated: false);
        Equivalence.Require(nameof(Lamina), new ServiceCollection().AddPlainWithLamina(), typeof(IHandler<>), decorated: false);
        Equivalence.Require(nameof(ServiceScan), new ServiceCollection().AddPlainWithServiceScan(), typeof(IHandler<>), decorated: false);
        Equivalence.Require(nameof(ZeroAlloc), new ServiceCollection().AddPlainWithZeroAlloc(), typeof(IHandler<>), decorated: false);
    }

    [Benchmark(Baseline = true)]
    public IServiceCollection Scrutor() => new ServiceCollection().AddPlainWithScrutor();

    [Benchmark]
    public IServiceCollection Lamina() => new ServiceCollection().AddPlainWithLamina();

    [Benchmark]
    public IServiceCollection ServiceScan() => new ServiceCollection().AddPlainWithServiceScan();

    [Benchmark]
    public IServiceCollection ZeroAlloc() => new ServiceCollection().AddPlainWithZeroAlloc();
}

[MemoryDiagnoser]
public class DecoratedRegistration
{
    [GlobalSetup]
    public void RequireEquivalence()
    {
        Equivalence.Require(nameof(Scrutor), new ServiceCollection().AddDecoratedWithScrutor(), typeof(IHandler<>), decorated: true);
        Equivalence.Require(nameof(Lamina), new ServiceCollection().AddDecoratedWithLamina(), typeof(IHandler<>), decorated: true);
    }

    [Benchmark(Baseline = true)]
    public IServiceCollection Scrutor() => new ServiceCollection().AddDecoratedWithScrutor();

    [Benchmark]
    public IServiceCollection Lamina() => new ServiceCollection().AddDecoratedWithLamina();
}

[MemoryDiagnoser]
public class Resolution
{
    private readonly ServiceProvider _scrutor = new ServiceCollection().AddPlainWithScrutor().BuildServiceProvider();
    private readonly ServiceProvider _lamina = new ServiceCollection().AddPlainWithLamina().BuildServiceProvider();
    private readonly ServiceProvider _serviceScan = new ServiceCollection().AddPlainWithServiceScan().BuildServiceProvider();
    private readonly ServiceProvider _zeroAlloc = new ServiceCollection().AddPlainWithZeroAlloc().BuildServiceProvider();
    private readonly ServiceProvider _decoratedByScrutor = new ServiceCollection().AddDecoratedWithScrutor().BuildServiceProvider();
    private readonly ServiceProvider _decoratedByLamina = new ServiceCollection().AddDecoratedWithLamina().BuildServiceProvider();

    [GlobalSetup]
    public void RequireEquivalence()
    {
        new Registration().RequireEquivalence();
        new DecoratedRegistration().RequireEquivalence();
    }

    [GlobalCleanup]
    public void DisposeProviders()
    {
        _scrutor.Dispose();
        _lamina.Dispose();
        _serviceScan.Dispose();
        _zeroAlloc.Dispose();
        _decoratedByScrutor.Dispose();
        _decoratedByLamina.Dispose();
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Plain")]
    public IHandler<Message050> Scrutor() => _scrutor.GetRequiredService<IHandler<Message050>>();

    [Benchmark]
    [BenchmarkCategory("Plain")]
    public IHandler<Message050> Lamina() => _lamina.GetRequiredService<IHandler<Message050>>();

    [Benchmark]
    [BenchmarkCategory("Plain")]
    public IHandler<Message050> ServiceScan() => _serviceScan.GetRequiredService<IHandler<Message050>>();

    [Benchmark]
    [BenchmarkCategory("Plain")]
    public IHandler<Message050> ZeroAlloc() => _zeroAlloc.GetRequiredService<IHandler<Message050>>();

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Decorated")]
    public IHandler<Message050> ScrutorDecorated() => _decoratedByScrutor.GetRequiredService<IHandler<Message050>>();

    [Benchmark]
    [BenchmarkCategory("Decorated")]
    public IHandler<Message050> LaminaDecorated() => _decoratedByLamina.GetRequiredService<IHandler<Message050>>();
}

/// <summary>Registers, builds the provider and resolves one handler once per process, so the measurement includes the
/// assembly loading, reflection and JIT work a real application pays on its first start.</summary>
[SimpleJob(RunStrategy.ColdStart, launchCount: 30, warmupCount: 0, iterationCount: 1, invocationCount: 1)]
[MemoryDiagnoser]
public class Startup
{
    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Plain")]
    public int Scrutor() => Resolve(new ServiceCollection().AddPlainWithScrutor());

    [Benchmark]
    [BenchmarkCategory("Plain")]
    public int Lamina() => Resolve(new ServiceCollection().AddPlainWithLamina());

    [Benchmark]
    [BenchmarkCategory("Plain")]
    public int ServiceScan() => Resolve(new ServiceCollection().AddPlainWithServiceScan());

    [Benchmark]
    [BenchmarkCategory("Plain")]
    public int ZeroAlloc() => Resolve(new ServiceCollection().AddPlainWithZeroAlloc());

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Decorated")]
    public int ScrutorDecorated() => ResolveDecorated(new ServiceCollection().AddDecoratedWithScrutor());

    [Benchmark]
    [BenchmarkCategory("Decorated")]
    public int LaminaDecorated() => ResolveDecorated(new ServiceCollection().AddDecoratedWithLamina());

    private static int Resolve(IServiceCollection services)
    {
        using ServiceProvider provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IHandler<Message050>>().Handle(new Message050());
    }

    private static int ResolveDecorated(IServiceCollection services)
    {
        using ServiceProvider provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IHandler<Message050>>().Handle(new Message050());
    }
}
