namespace Lamina;

/// <summary>Decorates a service with several decorators, listed outermost first as the resolved chain reads. The
/// registration method throws a <see cref="DecorationException"/> when the service has no registration.</summary>
/// <param name="serviceType">The service to decorate. An open generic type decorates every closed registration of
/// it.</param>
/// <param name="decoratorTypes">The decorators, outermost first.</param>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class DecorateChainAttribute(Type serviceType, params Type[] decoratorTypes) : Attribute
{
    /// <summary>The service whose registrations are decorated.</summary>
    public Type ServiceType { get; } = serviceType;

    /// <summary>The decorators, outermost first.</summary>
    public Type[] DecoratorTypes { get; } = decoratorTypes;

    /// <summary>Decorates only the keyed registrations under this key. Defaults to <see langword="null"/>, which
    /// decorates the unkeyed registrations.</summary>
    public object? ServiceKey { get; set; }

    /// <summary>Applies the decoration only when this service type is registered at the time the registration method
    /// runs. Defaults to <see langword="null"/>, which always applies it.</summary>
    public Type? WhenRegistered { get; set; }
}
