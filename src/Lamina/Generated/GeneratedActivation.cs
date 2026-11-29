using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Generated;

/// <summary>The optional service lookups generated registration methods call; not for hand-written code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class GeneratedActivation
{
    /// <summary>Resolves <typeparamref name="T"/>, or returns <paramref name="defaultValue"/> when it is not
    /// registered.</summary>
    /// <typeparam name="T">The service to resolve.</typeparam>
    /// <param name="provider">The provider to resolve from.</param>
    /// <param name="defaultValue">The value returned when the service is not registered.</param>
    /// <returns>The resolved service, or <paramref name="defaultValue"/>.</returns>
    public static T GetServiceOrDefault<T>(IServiceProvider provider, T defaultValue)
    {
        ArgumentNullException.ThrowIfNull(provider);

        return provider.GetService(typeof(T)) is T service ? service : defaultValue;
    }

    /// <summary>Resolves <typeparamref name="T"/> under <paramref name="serviceKey"/>, or returns
    /// <paramref name="defaultValue"/> when it is not registered.</summary>
    /// <typeparam name="T">The service to resolve.</typeparam>
    /// <param name="provider">The provider to resolve from.</param>
    /// <param name="serviceKey">The key the service is registered under.</param>
    /// <param name="defaultValue">The value returned when the service is not registered.</param>
    /// <returns>The resolved service, or <paramref name="defaultValue"/>.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="provider"/> does not support keyed
    /// services.</exception>
    public static T GetKeyedServiceOrDefault<T>(IServiceProvider provider, object? serviceKey, T defaultValue)
    {
        ArgumentNullException.ThrowIfNull(provider);

        if (provider is not IKeyedServiceProvider keyedProvider)
        {
            throw new InvalidOperationException("This service provider doesn't support keyed services.");
        }

        return keyedProvider.GetKeyedService(typeof(T), serviceKey) is T service ? service : defaultValue;
    }
}
