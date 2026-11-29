using System.ComponentModel;

namespace Lamina.Generated;

/// <summary>One decoration that generated registration methods pass to <see cref="GeneratedDecoration.Apply"/>; not for
/// hand-written code.</summary>
/// <param name="serviceType">The service to decorate, which may be an open generic type.</param>
/// <param name="decoratorType">The decorator type, named in exception messages.</param>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class GeneratedDecorator(Type serviceType, Type decoratorType)
{
    internal Type ServiceType { get; } = serviceType;

    internal Type DecoratorType { get; } = decoratorType;

    /// <summary>The key of the registrations to decorate. Defaults to <see langword="null"/>, which decorates the
    /// unkeyed registrations.</summary>
    public object? ServiceKey { internal get; init; }

    /// <summary>The service type that must be registered for the decoration to apply. Defaults to
    /// <see langword="null"/>, which always applies it.</summary>
    public Type? WhenRegistered { internal get; init; }

    /// <summary>Whether <see cref="GeneratedDecoration.Apply"/> throws a <see cref="DecorationException"/> when it
    /// decorates no registration. Defaults to <see langword="false"/>.</summary>
    public bool Required { internal get; init; }
}
