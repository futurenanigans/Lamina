namespace Lamina;

/// <summary>Wraps every registration of a service in a decorator. The registration method throws a
/// <see cref="DecorationException"/> when the service has no registration.</summary>
/// <param name="serviceType">The service to decorate. An open generic type decorates every closed registration of
/// it.</param>
/// <param name="decoratorType">The decorator, which implements the service and takes it as a constructor
/// parameter.</param>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class DecorateAttribute(Type serviceType, Type decoratorType) : Attribute
{
    /// <summary>The service whose registrations are decorated.</summary>
    public Type ServiceType { get; } = serviceType;

    /// <summary>The type that wraps each registration.</summary>
    public Type DecoratorType { get; } = decoratorType;

    /// <summary>Decorates only the keyed registrations under this key. Defaults to <see langword="null"/>, which
    /// decorates the unkeyed registrations.</summary>
    public object? ServiceKey { get; set; }

    /// <summary>Applies the decoration only when this service type is registered at the time the registration method
    /// runs. Defaults to <see langword="null"/>, which always applies it.</summary>
    public Type? WhenRegistered { get; set; }
}
