using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

/// <summary>Resolves decorated services without their decorators.</summary>
public static class LaminaServiceProviderExtensions
{
    /// <summary>Resolves the last decorated unkeyed registration of <typeparamref name="TService"/> without its
    /// decorators.</summary>
    /// <typeparam name="TService">The decorated service.</typeparam>
    /// <param name="provider">The provider to resolve from.</param>
    /// <returns>The instance the innermost decorator wraps.</returns>
    /// <exception cref="DecorationException">No unkeyed registration of <typeparamref name="TService"/> has been
    /// decorated.</exception>
    public static TService GetRequiredUndecoratedService<TService>(this IServiceProvider provider)
        where TService : notnull =>
        provider.GetRequiredUndecoratedKeyedService<TService>(serviceKey: null);

    /// <summary>Resolves the last decorated registration of <typeparamref name="TService"/> under
    /// <paramref name="serviceKey"/> without its decorators.</summary>
    /// <typeparam name="TService">The decorated service.</typeparam>
    /// <param name="provider">The provider to resolve from.</param>
    /// <param name="serviceKey">The key the service is registered under, or <see langword="null"/> for an unkeyed
    /// service.</param>
    /// <returns>The instance the innermost decorator wraps.</returns>
    /// <exception cref="DecorationException">No registration of <typeparamref name="TService"/> under
    /// <paramref name="serviceKey"/> has been decorated.</exception>
    public static TService GetRequiredUndecoratedKeyedService<TService>(this IServiceProvider provider, object? serviceKey)
        where TService : notnull
    {
        ArgumentNullException.ThrowIfNull(provider);

        List<DecoratedServiceKey> keys = KeysFor(provider, typeof(TService), serviceKey);
        for (int i = keys.Count - 1; i >= 0; i--)
        {
            if (TryResolve<TService>(provider, keys[i], out TService? service))
            {
                return service;
            }
        }

        throw new DecorationException(
            $"No registration of {Decorator.Describe(typeof(TService), serviceKey)} has been decorated, so there is no undecorated instance to resolve.");
    }

    /// <summary>Resolves every decorated unkeyed registration of <typeparamref name="TService"/> without its
    /// decorators.</summary>
    /// <typeparam name="TService">The decorated service.</typeparam>
    /// <param name="provider">The provider to resolve from.</param>
    /// <returns>The instances the innermost decorators wrap, in registration order. The sequence is empty when no
    /// unkeyed registration of <typeparamref name="TService"/> has been decorated.</returns>
    public static IEnumerable<TService> GetUndecoratedServices<TService>(this IServiceProvider provider)
        where TService : notnull =>
        provider.GetUndecoratedKeyedServices<TService>(serviceKey: null);

    /// <summary>Resolves every decorated registration of <typeparamref name="TService"/> under
    /// <paramref name="serviceKey"/> without its decorators.</summary>
    /// <typeparam name="TService">The decorated service.</typeparam>
    /// <param name="provider">The provider to resolve from.</param>
    /// <param name="serviceKey">The key the service is registered under, or <see langword="null"/> for an unkeyed
    /// service.</param>
    /// <returns>The instances the innermost decorators wrap, in registration order. The sequence is empty when no
    /// registration of <typeparamref name="TService"/> under <paramref name="serviceKey"/> has been
    /// decorated.</returns>
    public static IEnumerable<TService> GetUndecoratedKeyedServices<TService>(this IServiceProvider provider, object? serviceKey)
        where TService : notnull
    {
        ArgumentNullException.ThrowIfNull(provider);

        var services = new List<TService>();
        foreach (DecoratedServiceKey key in KeysFor(provider, typeof(TService), serviceKey))
        {
            if (TryResolve<TService>(provider, key, out TService? service))
            {
                services.Add(service);
            }
        }

        return services;
    }

    private static List<DecoratedServiceKey> KeysFor(IServiceProvider provider, Type serviceType, object? serviceKey) =>
        provider.GetService<UndecoratedServices>() is { } undecorated ? undecorated.KeysFor(serviceType, serviceKey) : [];

    // The generic GetKeyedService<T> unboxes a missing value-type service from null and throws; the untyped lookup reports it as absent.
    // test: {"project":"../../tests/Lamina.Tests/Lamina.Tests.csproj","framework":"net10.0","member":"M:Lamina.Tests.Decoration.DecorationTests.ReplacingADecoratedValueTypeServiceLeavesNoUndecoratedInstanceToResolve"}
    private static bool TryResolve<TService>(IServiceProvider provider, DecoratedServiceKey key, [MaybeNullWhen(false)] out TService service)
        where TService : notnull
    {
        if (provider is not IKeyedServiceProvider keyedProvider)
        {
            service = provider.GetRequiredKeyedService<TService>(key);
            return true;
        }

        if (keyedProvider.GetKeyedService(typeof(TService), key) is TService resolved)
        {
            service = resolved;
            return true;
        }

        service = default;
        return false;
    }
}
