using Scrutor;

namespace Lamina.ScrutorParity.Tests;

// Scrutor 7.0.0 keeps DecorationStrategy.WithType internal; a subclass is its only public route to keyed decoration.
public sealed class KeyedTypeDecoration(Type serviceType, string serviceKey, Type decoratorType)
    : DecorationStrategy(serviceType, serviceKey)
{
    public override Func<IServiceProvider, object?, object> CreateDecorator(Type serviceType, string serviceKey) =>
        TypeDecorator(serviceType, serviceKey, decoratorType);

    protected override bool CanDecorate(Type serviceType) => serviceType == ServiceType;
}
