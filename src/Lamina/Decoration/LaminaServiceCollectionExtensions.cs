using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

/// <summary>Decorates registered services with a lambda at run time, without generated code.</summary>
public static class LaminaServiceCollectionExtensions
{
    /// <summary>Wraps every unkeyed registration of <typeparamref name="TService"/> in the result of
    /// <paramref name="decorator"/>.</summary>
    /// <typeparam name="TService">The service to decorate.</typeparam>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps.</param>
    /// <returns><paramref name="services"/>.</returns>
    /// <exception cref="DecorationException">No unkeyed registration of <typeparamref name="TService"/>
    /// exists.</exception>
    public static IServiceCollection Decorate<TService>(this IServiceCollection services, Func<TService, TService> decorator)
        where TService : notnull
    {
        ArgumentNullException.ThrowIfNull(decorator);

        return services.DecorateKeyed<TService>(serviceKey: null, (inner, _) => decorator(inner));
    }

    /// <summary>Wraps every unkeyed registration of <typeparamref name="TService"/> in the result of
    /// <paramref name="decorator"/>.</summary>
    /// <typeparam name="TService">The service to decorate.</typeparam>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps and the provider resolving it.</param>
    /// <returns><paramref name="services"/>.</returns>
    /// <exception cref="DecorationException">No unkeyed registration of <typeparamref name="TService"/>
    /// exists.</exception>
    public static IServiceCollection Decorate<TService>(
        this IServiceCollection services,
        Func<TService, IServiceProvider, TService> decorator)
        where TService : notnull =>
        services.DecorateKeyed(serviceKey: null, decorator);

    /// <summary>Wraps every registration of <typeparamref name="TService"/> under <paramref name="serviceKey"/> in the
    /// result of <paramref name="decorator"/>.</summary>
    /// <typeparam name="TService">The service to decorate.</typeparam>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="serviceKey">The key of the registrations to decorate, or <see langword="null"/> for the unkeyed
    /// registrations.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps and the provider resolving it.</param>
    /// <returns><paramref name="services"/>.</returns>
    /// <exception cref="DecorationException">No registration of <typeparamref name="TService"/> under
    /// <paramref name="serviceKey"/> exists, or a matching registration was made under
    /// <see cref="KeyedService.AnyKey"/> by type or by factory, or its implementation has a constructor parameter
    /// marked with <see cref="ServiceKeyAttribute"/>.</exception>
    public static IServiceCollection DecorateKeyed<TService>(
        this IServiceCollection services,
        object? serviceKey,
        Func<TService, IServiceProvider, TService> decorator)
        where TService : notnull
    {
        if (!services.TryDecorateKeyed(serviceKey, decorator))
        {
            throw new DecorationException(
                $"No registered service of type {Decorator.Describe(typeof(TService), serviceKey)} could be decorated.");
        }

        return services;
    }

    /// <summary>Wraps every unkeyed registration of <typeparamref name="TService"/> in the result of
    /// <paramref name="decorator"/>, and does nothing when there is none.</summary>
    /// <typeparam name="TService">The service to decorate.</typeparam>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps.</param>
    /// <returns><see langword="true"/> when at least one registration was decorated; otherwise
    /// <see langword="false"/>.</returns>
    public static bool TryDecorate<TService>(this IServiceCollection services, Func<TService, TService> decorator)
        where TService : notnull
    {
        ArgumentNullException.ThrowIfNull(decorator);

        return services.TryDecorateKeyed<TService>(serviceKey: null, (inner, _) => decorator(inner));
    }

    /// <summary>Wraps every unkeyed registration of <typeparamref name="TService"/> in the result of
    /// <paramref name="decorator"/>, and does nothing when there is none.</summary>
    /// <typeparam name="TService">The service to decorate.</typeparam>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps and the provider resolving it.</param>
    /// <returns><see langword="true"/> when at least one registration was decorated; otherwise
    /// <see langword="false"/>.</returns>
    public static bool TryDecorate<TService>(
        this IServiceCollection services,
        Func<TService, IServiceProvider, TService> decorator)
        where TService : notnull =>
        services.TryDecorateKeyed(serviceKey: null, decorator);

    /// <summary>Wraps every registration of <typeparamref name="TService"/> under <paramref name="serviceKey"/> in the
    /// result of <paramref name="decorator"/>, and does nothing when there is none.</summary>
    /// <typeparam name="TService">The service to decorate.</typeparam>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="serviceKey">The key of the registrations to decorate, or <see langword="null"/> for the unkeyed
    /// registrations.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps and the provider resolving it.</param>
    /// <returns><see langword="true"/> when at least one registration was decorated; otherwise
    /// <see langword="false"/>.</returns>
    /// <exception cref="DecorationException">A matching registration was made under <see cref="KeyedService.AnyKey"/>
    /// by type or by factory, or its implementation has a constructor parameter marked with
    /// <see cref="ServiceKeyAttribute"/>.</exception>
    public static bool TryDecorateKeyed<TService>(
        this IServiceCollection services,
        object? serviceKey,
        Func<TService, IServiceProvider, TService> decorator)
        where TService : notnull
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(decorator);

        object Factory(object inner, IServiceProvider provider) => decorator((TService)inner, provider);

        return Decorator.Decorate(services, typeof(TService), serviceKey, _ => Factory) > 0;
    }

    /// <summary>Wraps every unkeyed registration of <paramref name="serviceType"/> in the result of
    /// <paramref name="decorator"/>.</summary>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="serviceType">The service to decorate. An open generic type decorates every closed registration of
    /// it.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps.</param>
    /// <returns><paramref name="services"/>.</returns>
    /// <exception cref="DecorationException">No unkeyed registration of <paramref name="serviceType"/>
    /// exists.</exception>
    public static IServiceCollection Decorate(this IServiceCollection services, Type serviceType, Func<object, object> decorator)
    {
        ArgumentNullException.ThrowIfNull(decorator);

        return services.DecorateKeyed(serviceType, serviceKey: null, (inner, _) => decorator(inner));
    }

    /// <summary>Wraps every unkeyed registration of <paramref name="serviceType"/> in the result of
    /// <paramref name="decorator"/>.</summary>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="serviceType">The service to decorate. An open generic type decorates every closed registration of
    /// it.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps and the provider resolving it.</param>
    /// <returns><paramref name="services"/>.</returns>
    /// <exception cref="DecorationException">No unkeyed registration of <paramref name="serviceType"/>
    /// exists.</exception>
    public static IServiceCollection Decorate(
        this IServiceCollection services,
        Type serviceType,
        Func<object, IServiceProvider, object> decorator) =>
        services.DecorateKeyed(serviceType, serviceKey: null, decorator);

    /// <summary>Wraps every registration of <paramref name="serviceType"/> under <paramref name="serviceKey"/> in the
    /// result of <paramref name="decorator"/>.</summary>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="serviceType">The service to decorate. An open generic type decorates every closed registration of
    /// it.</param>
    /// <param name="serviceKey">The key of the registrations to decorate, or <see langword="null"/> for the unkeyed
    /// registrations.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps and the provider resolving it.</param>
    /// <returns><paramref name="services"/>.</returns>
    /// <exception cref="DecorationException">No registration of <paramref name="serviceType"/> under
    /// <paramref name="serviceKey"/> exists, or a matching registration was made under
    /// <see cref="KeyedService.AnyKey"/> by type or by factory, or its implementation has a constructor parameter
    /// marked with <see cref="ServiceKeyAttribute"/>.</exception>
    public static IServiceCollection DecorateKeyed(
        this IServiceCollection services,
        Type serviceType,
        object? serviceKey,
        Func<object, IServiceProvider, object> decorator)
    {
        if (!services.TryDecorateKeyed(serviceType, serviceKey, decorator))
        {
            throw new DecorationException(
                $"No registered service of type {Decorator.Describe(serviceType, serviceKey)} could be decorated.");
        }

        return services;
    }

    /// <summary>Wraps every unkeyed registration of <paramref name="serviceType"/> in the result of
    /// <paramref name="decorator"/>, and does nothing when there is none.</summary>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="serviceType">The service to decorate. An open generic type decorates every closed registration of
    /// it.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps.</param>
    /// <returns><see langword="true"/> when at least one registration was decorated; otherwise
    /// <see langword="false"/>.</returns>
    public static bool TryDecorate(this IServiceCollection services, Type serviceType, Func<object, object> decorator)
    {
        ArgumentNullException.ThrowIfNull(decorator);

        return services.TryDecorateKeyed(serviceType, serviceKey: null, (inner, _) => decorator(inner));
    }

    /// <summary>Wraps every unkeyed registration of <paramref name="serviceType"/> in the result of
    /// <paramref name="decorator"/>, and does nothing when there is none.</summary>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="serviceType">The service to decorate. An open generic type decorates every closed registration of
    /// it.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps and the provider resolving it.</param>
    /// <returns><see langword="true"/> when at least one registration was decorated; otherwise
    /// <see langword="false"/>.</returns>
    public static bool TryDecorate(
        this IServiceCollection services,
        Type serviceType,
        Func<object, IServiceProvider, object> decorator) =>
        services.TryDecorateKeyed(serviceType, serviceKey: null, decorator);

    /// <summary>Wraps every registration of <paramref name="serviceType"/> under <paramref name="serviceKey"/> in the
    /// result of <paramref name="decorator"/>, and does nothing when there is none.</summary>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="serviceType">The service to decorate. An open generic type decorates every closed registration of
    /// it.</param>
    /// <param name="serviceKey">The key of the registrations to decorate, or <see langword="null"/> for the unkeyed
    /// registrations.</param>
    /// <param name="decorator">Builds the decorator from the instance it wraps and the provider resolving it.</param>
    /// <returns><see langword="true"/> when at least one registration was decorated; otherwise
    /// <see langword="false"/>.</returns>
    /// <exception cref="DecorationException">A matching registration was made under <see cref="KeyedService.AnyKey"/>
    /// by type or by factory, or its implementation has a constructor parameter marked with
    /// <see cref="ServiceKeyAttribute"/>.</exception>
    public static bool TryDecorateKeyed(
        this IServiceCollection services,
        Type serviceType,
        object? serviceKey,
        Func<object, IServiceProvider, object> decorator)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(serviceType);
        ArgumentNullException.ThrowIfNull(decorator);

        return Decorator.Decorate(services, serviceType, serviceKey, _ => decorator) > 0;
    }

    /// <summary>Tells whether <paramref name="descriptor"/> is a registration a decorator wraps, which decoration moved
    /// to a private key.</summary>
    /// <param name="descriptor">The registration to inspect.</param>
    /// <returns><see langword="true"/> for a registration a decorator wraps; <see langword="false"/> for the
    /// registration that resolves the decorator and for one that was never decorated.</returns>
    public static bool IsDecoratedInner(this ServiceDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        return descriptor.ServiceKey is DecoratedServiceKey;
    }
}
