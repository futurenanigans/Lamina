using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Generated;

/// <summary>The decoration entry point generated registration methods call; not for hand-written code.</summary>
/// <remarks>A null factory marks a closed service type the decorator's generic constraints exclude, and it is skipped
/// as Scrutor skips it. A closed type missing from the factories throws instead of being left undecorated, since an
/// undecorated service would silently bypass whatever the decorator enforces.</remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class GeneratedDecoration
{
    /// <summary>Wraps every registration <paramref name="decorator"/> matches in the decorator its closed service
    /// type's factory builds.</summary>
    /// <param name="services">The collection that holds the registrations.</param>
    /// <param name="decorator">The service, key and conditions of the decoration.</param>
    /// <param name="factories">The decorator factory for each closed service type. A <see langword="null"/> factory
    /// leaves that type undecorated.</param>
    /// <exception cref="DecorationException">A matching registration has a closed service type missing from
    /// <paramref name="factories"/>, a matching keyed registration cannot be decorated, or nothing was decorated and
    /// <see cref="GeneratedDecorator.Required"/> is set.</exception>
    public static void Apply(IServiceCollection services, GeneratedDecorator decorator, IReadOnlyDictionary<Type, Func<object, IServiceProvider, object>?> factories)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(decorator);
        ArgumentNullException.ThrowIfNull(factories);

        if (decorator.WhenRegistered is { } whenRegistered && !services.Any(descriptor => descriptor.ServiceType == whenRegistered))
        {
            return;
        }

        int decorated = Decorator.Decorate(
            services,
            decorator.ServiceType,
            decorator.ServiceKey,
            closedType => factories.TryGetValue(closedType, out Func<object, IServiceProvider, object>? factory)
                ? factory
                : throw new DecorationException(
                    $"{closedType} is registered, but no {decorator.DecoratorType} factory was generated for it. Factories are " +
                    "generated for the closed service types implemented by classes the generator can see: those in the " +
                    "compilation declaring the registration method and in the assemblies its [Scan] attributes name. " +
                    $"Scan the implementation's assembly, or decorate {closedType} explicitly in a registration method of its own."));

        if (decorated == 0 && decorator.Required)
        {
            throw new DecorationException(
                $"No registered service of type {Decorator.Describe(decorator.ServiceType, decorator.ServiceKey)} " +
                $"could be decorated with {decorator.DecoratorType}.");
        }
    }
}
