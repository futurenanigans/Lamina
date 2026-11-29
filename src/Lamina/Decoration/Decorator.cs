using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

/// <summary>Rewrites matching descriptors so each resolves through its decorator.</summary>
/// <remarks>The descriptor being decorated moves to a private key with its lifetime unchanged, so the container still
/// owns and disposes the inner instance, and a later decoration wraps the previous outermost one. The key a registration
/// moves to on its first decoration is recorded in <see cref="UndecoratedServices"/>.</remarks>
internal static class Decorator
{
    public static int Decorate(
        IServiceCollection services,
        Type serviceType,
        object? serviceKey,
        Func<Type, Func<object, IServiceProvider, object>?> factoryFor)
    {
        for (int i = services.Count - 1; i >= 0; i--)
        {
            if (FactoryFor(services[i], serviceType, serviceKey, factoryFor) is not null)
            {
                ThrowIfInnerDependsOnItsKey(services[i]);
            }
        }

        int decorated = 0;
        var undecorated = new List<DecoratedServiceKey>();

        for (int i = services.Count - 1; i >= 0; i--)
        {
            ServiceDescriptor descriptor = services[i];

            Func<object, IServiceProvider, object>? factory = FactoryFor(descriptor, serviceType, serviceKey, factoryFor);
            if (factory is null)
            {
                continue;
            }

            var innerKey = new DecoratedServiceKey(descriptor.ServiceType, descriptor.ServiceKey);
            if (!IsDecoration(descriptor))
            {
                undecorated.Add(innerKey);
            }

            services.Add(WithKey(descriptor, innerKey));
            services[i] = Decorated(descriptor, innerKey, factory);
            decorated++;
        }

        undecorated.Reverse();
        UndecoratedServices.Record(services, undecorated);

        return decorated;
    }

    // Stryker disable all : formats exception message text only
    public static string Describe(Type serviceType, object? serviceKey) =>
        serviceKey is null ? serviceType.ToString() : $"{serviceType} (key: {serviceKey})";

    // Stryker restore all

    private static Func<object, IServiceProvider, object>? FactoryFor(
        ServiceDescriptor descriptor,
        Type serviceType,
        object? serviceKey,
        Func<Type, Func<object, IServiceProvider, object>?> factoryFor) =>
        descriptor.ServiceKey is DecoratedServiceKey
        || !Equals(descriptor.ServiceKey, serviceKey)
        || !Matches(descriptor.ServiceType, serviceType)
            ? null
            : factoryFor(descriptor.ServiceType);

    private static void ThrowIfInnerDependsOnItsKey(ServiceDescriptor descriptor)
    {
        if (!descriptor.IsKeyedService)
        {
            return;
        }

        if (Equals(descriptor.ServiceKey, KeyedService.AnyKey) && descriptor.KeyedImplementationInstance is null && !IsDecoration(descriptor))
        {
            throw new DecorationException(
                $"{Describe(descriptor.ServiceType, descriptor.ServiceKey)} cannot be decorated: it is registered under " +
                "KeyedService.AnyKey. A decorated registration is resolved under a private key, so it would no longer " +
                "receive the requested key or be created once per key.");
        }

        if (descriptor.KeyedImplementationType is { } implementationType
            && ServiceKeyParameter(implementationType) is { } parameter)
        {
            throw new DecorationException(
                $"{Describe(descriptor.ServiceType, descriptor.ServiceKey)} cannot be decorated: the constructor parameter " +
                $"'{parameter.Name}' of {implementationType} takes [ServiceKey]. A decorated registration is resolved under " +
                "a private key, so the parameter would not receive the key the service was registered under.");
        }
    }

    private static ParameterInfo? ServiceKeyParameter(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type implementationType)
    {
        foreach (ConstructorInfo constructor in implementationType.GetConstructors())
        {
            foreach (ParameterInfo parameter in constructor.GetParameters())
            {
                if (parameter.IsDefined(typeof(ServiceKeyAttribute), inherit: false))
                {
                    return parameter;
                }
            }
        }

        return null;
    }

    private static bool Matches(Type candidate, Type serviceType) =>
        serviceType.IsGenericTypeDefinition
            ? candidate.IsConstructedGenericType && candidate.GetGenericTypeDefinition() == serviceType
            : candidate == serviceType;

    private static ServiceDescriptor WithKey(ServiceDescriptor descriptor, DecoratedServiceKey key)
    {
        if (descriptor.IsKeyedService)
        {
            object? originalKey = descriptor.ServiceKey;

            return descriptor switch
            {
                { KeyedImplementationType: { } type } => new ServiceDescriptor(descriptor.ServiceType, key, type, descriptor.Lifetime),
                { KeyedImplementationFactory: { } factory } => new ServiceDescriptor(
                    descriptor.ServiceType,
                    key,
                    (provider, _) => factory(provider, originalKey),
                    descriptor.Lifetime),
                { KeyedImplementationInstance: { } instance } => new ServiceDescriptor(descriptor.ServiceType, key, instance),
                _ => throw new ArgumentException($"The descriptor for {descriptor.ServiceType} has no implementation.", nameof(descriptor)),
            };
        }

        return descriptor switch
        {
            { ImplementationType: { } type } => new ServiceDescriptor(descriptor.ServiceType, key, type, descriptor.Lifetime),
            { ImplementationFactory: { } factory } => new ServiceDescriptor(
                descriptor.ServiceType,
                key,
                (provider, _) => factory(provider),
                descriptor.Lifetime),
            { ImplementationInstance: { } instance } => new ServiceDescriptor(descriptor.ServiceType, key, instance),
            _ => throw new ArgumentException($"The descriptor for {descriptor.ServiceType} has no implementation.", nameof(descriptor)),
        };
    }

    // A slot decorated before resolves through a Decoration; only a first decoration records the registration as undecorated.
    // test: {"project":"../../tests/Lamina.Tests/Lamina.Tests.csproj","framework":"net10.0","member":"M:Lamina.Tests.Decoration.DecorationTests.UndecoratedServiceIsTheInstanceBeneathEveryDecorator"}
    private static bool IsDecoration(ServiceDescriptor descriptor) =>
        (descriptor.IsKeyedService ? descriptor.KeyedImplementationFactory?.Target : descriptor.ImplementationFactory?.Target) is Decoration;

    private static ServiceDescriptor Decorated(ServiceDescriptor descriptor, DecoratedServiceKey innerKey, Func<object, IServiceProvider, object> factory)
    {
        var decoration = new Decoration(descriptor.ServiceType, innerKey, factory);

        return descriptor.IsKeyedService
            ? new ServiceDescriptor(descriptor.ServiceType, descriptor.ServiceKey, decoration.CreateKeyed, descriptor.Lifetime)
            : new ServiceDescriptor(descriptor.ServiceType, decoration.Create, descriptor.Lifetime);
    }

    private sealed class Decoration(Type serviceType, DecoratedServiceKey innerKey, Func<object, IServiceProvider, object> factory)
    {
        public object Create(IServiceProvider provider) => factory(provider.GetRequiredKeyedService(serviceType, innerKey), provider);

        public object CreateKeyed(IServiceProvider provider, object? serviceKey) => Create(provider);
    }
}
