using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Lamina.ScrutorParity.Tests;

public sealed record Probe(string Name, Func<IServiceProvider, IEnumerable<ILink>> Resolve);

public sealed record LinkFact(
    string Probe,
    int Entry,
    int Depth,
    Type Type,
    bool SameInScope,
    bool SameAcrossScopes,
    bool DisposedWithScope,
    bool DisposedWithProvider);

public sealed record Observation(
    IReadOnlyList<ServiceLifetime> SlotLifetimes,
    IReadOnlyList<ServiceLifetime> AllLifetimes,
    IReadOnlyList<LinkFact> Links)
{
    public static Observation Of(IServiceCollection services, Type serviceType, object? serviceKey, IReadOnlyList<Probe> probes)
    {
        ServiceLifetime[] slotLifetimes = services
            .Where(descriptor => descriptor.ServiceType == serviceType && Equals(descriptor.ServiceKey, serviceKey))
            .Select(descriptor => descriptor.Lifetime)
            .ToArray();
        ServiceLifetime[] allLifetimes = services
            .Where(descriptor => descriptor.ServiceType == serviceType)
            .Select(descriptor => descriptor.Lifetime)
            .Order()
            .ToArray();

        var options = new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true };
        using ServiceProvider provider = services.BuildServiceProvider(options);
        using IServiceScope first = provider.CreateScope();
        using IServiceScope second = provider.CreateScope();
        List<Resolved> resolved = Resolve(first.ServiceProvider, probes);
        List<Resolved> again = Resolve(first.ServiceProvider, probes);
        List<Resolved> other = Resolve(second.ServiceProvider, probes);

        first.Dispose();
        bool[] disposedWithScope = resolved.Select(item => IsDisposed(item.Link)).ToArray();
        second.Dispose();
        provider.Dispose();

        LinkFact[] links = resolved
            .Select((item, index) => new LinkFact(
                item.Probe,
                item.Entry,
                item.Depth,
                item.Link.GetType(),
                ReferenceEquals(item.Link, again[index].Link),
                ReferenceEquals(item.Link, other[index].Link),
                disposedWithScope[index],
                IsDisposed(item.Link)))
            .ToArray();
        return new Observation(slotLifetimes, allLifetimes, links);
    }

    public static void AssertParity(Observation scrutor, Observation lamina)
    {
        Assert.Equal(scrutor.Links, lamina.Links);
        Assert.Equal(scrutor.SlotLifetimes, lamina.SlotLifetimes);
        Assert.Equal(scrutor.AllLifetimes, lamina.AllLifetimes);
    }

    private static List<Resolved> Resolve(IServiceProvider provider, IReadOnlyList<Probe> probes)
    {
        var resolved = new List<Resolved>();
        foreach (Probe probe in probes)
        {
            int entry = 0;
            foreach (ILink head in probe.Resolve(provider))
            {
                int depth = 0;
                for (ILink? link = head; link is not null; link = link.Inner)
                {
                    resolved.Add(new Resolved(probe.Name, entry, depth, link));
                    depth++;
                }

                entry++;
            }
        }

        return resolved;
    }

    private static bool IsDisposed(ILink link) => link is Widget { IsDisposed: true };

    private sealed record Resolved(string Probe, int Entry, int Depth, ILink Link);
}

public static class WidgetProbes
{
    public static IReadOnlyList<Probe> For(object? serviceKey)
    {
        if (serviceKey is null)
        {
            return
            [
                new Probe("single", provider => [provider.GetRequiredService<IWidget>()]),
                new Probe("all", provider => provider.GetServices<IWidget>()),
            ];
        }

        return
        [
            new Probe("keyed single", provider => [provider.GetRequiredKeyedService<IWidget>(serviceKey)]),
            new Probe("keyed all", provider => provider.GetKeyedServices<IWidget>(serviceKey)),
            new Probe("unkeyed all", provider => provider.GetServices<IWidget>()),
        ];
    }

    public static IReadOnlyList<Probe> Enumerations { get; } =
    [
        new Probe("unkeyed all", provider => provider.GetServices<IWidget>()),
        new Probe("blue all", provider => provider.GetKeyedServices<IWidget>(WidgetKeys.Blue)),
        new Probe("red all", provider => provider.GetKeyedServices<IWidget>(WidgetKeys.Red)),
    ];
}
