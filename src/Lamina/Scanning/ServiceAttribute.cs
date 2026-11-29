using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

/// <summary>Declares how a scan with <see cref="RegisterAs.Attributes"/> registers the class it is applied
/// to.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class ServiceAttribute : Attribute
{
    /// <summary>Registers the class as itself, as every interface it implements and as every base class other than
    /// <see cref="object"/>.</summary>
    public ServiceAttribute()
    {
    }

    /// <summary>Registers the class as <paramref name="serviceType"/>.</summary>
    /// <param name="serviceType">The service type the class is registered as.</param>
    public ServiceAttribute(Type serviceType) => ServiceType = serviceType;

    /// <summary>The service type the class is registered as. It is <see langword="null"/> when the class is registered
    /// as itself, its interfaces and its base classes.</summary>
    public Type? ServiceType { get; }

    /// <summary>The lifetime of the registration. Defaults to <see cref="ServiceLifetime.Transient"/>.</summary>
    public ServiceLifetime Lifetime { get; set; } = ServiceLifetime.Transient;

    /// <summary>Registers the class as a keyed service under this key. Defaults to <see langword="null"/>, which
    /// registers an unkeyed service.</summary>
    public object? ServiceKey { get; set; }
}

/// <summary>Declares that a scan with <see cref="RegisterAs.Attributes"/> registers the class it is applied to as
/// <typeparamref name="TService"/>.</summary>
/// <typeparam name="TService">The service type the class is registered as.</typeparam>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public sealed class ServiceAttribute<TService> : Attribute
{
    /// <summary>The lifetime of the registration. Defaults to <see cref="ServiceLifetime.Transient"/>.</summary>
    public ServiceLifetime Lifetime { get; set; } = ServiceLifetime.Transient;

    /// <summary>Registers the class as a keyed service under this key. Defaults to <see langword="null"/>, which
    /// registers an unkeyed service.</summary>
    public object? ServiceKey { get; set; }
}
