using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Lamina.Generated;

/// <summary>The registration entry point generated registration methods call; not for hand-written code.</summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class GeneratedRegistration
{
    /// <summary>Adds <paramref name="descriptor"/> to <paramref name="services"/> as <paramref name="strategy"/>
    /// directs.</summary>
    /// <param name="services">The collection to add to.</param>
    /// <param name="descriptor">The registration to add.</param>
    /// <param name="strategy">What to do about earlier registrations.</param>
    /// <exception cref="DuplicateServiceRegistrationException"><paramref name="strategy"/> is
    /// <see cref="RegistrationStrategy.Throw"/> and the service type and key are already registered.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="strategy"/> is not a defined value.</exception>
    public static void Add(IServiceCollection services, ServiceDescriptor descriptor, RegistrationStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(descriptor);

        switch (strategy)
        {
            case RegistrationStrategy.Append:
                services.Add(descriptor);
                break;
            case RegistrationStrategy.Skip:
                services.TryAdd(descriptor);
                break;
            case RegistrationStrategy.Throw:
                if (services.Any(existing => existing.ServiceType == descriptor.ServiceType && Equals(existing.ServiceKey, descriptor.ServiceKey)))
                {
                    throw new DuplicateServiceRegistrationException(
                        $"A service of type {Decorator.Describe(descriptor.ServiceType, descriptor.ServiceKey)} is already registered.");
                }

                services.Add(descriptor);
                break;
            case RegistrationStrategy.ReplaceServiceType:
                RemoveAll(services, existing => IsSameService(existing, descriptor));
                services.Add(descriptor);
                break;
            case RegistrationStrategy.ReplaceImplementationType:
                RemoveAll(services, existing => SharesImplementationType(existing, descriptor));
                services.Add(descriptor);
                break;
            case RegistrationStrategy.ReplaceAll:
                RemoveAll(services, existing => IsSameService(existing, descriptor) || SharesImplementationType(existing, descriptor));
                services.Add(descriptor);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(strategy), strategy, "Unknown registration strategy.");
        }
    }

    // A decorated registration sits under a private key that records the key it was registered with, and it is replaced
    // together with the decorators registered under that key.
    // test: {"project":"../../tests/Lamina.Tests/Lamina.Tests.csproj","framework":"net10.0","member":"M:Lamina.Tests.Scanning.ScanTests.ReplaceServiceTypeRemovesADecoratedRegistrationWithItsDecorator"}
    private static bool IsSameService(ServiceDescriptor existing, ServiceDescriptor descriptor) =>
        existing.ServiceType == descriptor.ServiceType
        && Equals(existing.ServiceKey is DecoratedServiceKey decorated ? decorated.OriginalKey : existing.ServiceKey, descriptor.ServiceKey);

    private static bool SharesImplementationType(ServiceDescriptor existing, ServiceDescriptor descriptor) =>
        ImplementationType(descriptor) is { } type && ImplementationType(existing) == type;

    private static Type? ImplementationType(ServiceDescriptor descriptor) =>
        descriptor.IsKeyedService ? descriptor.KeyedImplementationType : descriptor.ImplementationType;

    private static void RemoveAll(IServiceCollection services, Func<ServiceDescriptor, bool> predicate)
    {
        for (int i = services.Count - 1; i >= 0; i--)
        {
            if (predicate(services[i]))
            {
                services.RemoveAt(i);
            }
        }
    }
}
