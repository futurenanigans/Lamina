using Microsoft.Extensions.DependencyInjection;
using Scrutor;
using Lamina.ScrutorParity.Tests.Described;
using Xunit;

namespace Lamina.ScrutorParity.Tests.Described
{
    public interface IClock;

    public interface IAudit;

    [ServiceDescriptor(typeof(IClock), ServiceLifetime.Singleton)]
    [ServiceDescriptor<IAudit>(ServiceLifetime.Scoped, "audit")]
    [Service(typeof(IClock), Lifetime = ServiceLifetime.Singleton)]
    [Service<IAudit>(Lifetime = ServiceLifetime.Scoped, ServiceKey = "audit")]
    public sealed class Clock : IClock, IAudit;

    [ServiceDescriptor(null, ServiceLifetime.Transient, "spare")]
    [Service(ServiceKey = "spare")]
    public sealed class SpareClock : IClock;

    [ServiceDescriptor<IClock>("generic")]
    [Service<IClock>(ServiceKey = "generic")]
    public sealed class KeyedClock : IClock;

    [ServiceDescriptor]
    [Service]
    public abstract class StoreBase;

    public sealed class SqlStore : StoreBase;

    public sealed class Undescribed : IClock;
}

namespace Lamina.ScrutorParity.Tests
{
    public static partial class DescribedRegistrations
    {
        [Scan(InExactNamespacesOf = new[] { typeof(Clock) }, As = RegisterAs.Attributes)]
        public static partial IServiceCollection AddDescribed(this IServiceCollection services);
    }

    public class AttributeParityTests
    {
        [Fact]
        public void ServiceAttributesRegisterWhatScrutorRegistersFromItsOwnAttributes()
        {
            IServiceCollection scrutor = new ServiceCollection();
            scrutor.Scan(scan => scan
                .FromAssemblyOf<Clock>()
                .AddClasses(classes => classes.InExactNamespaceOf<Clock>())
                .UsingAttributes());
            IServiceCollection lamina = new ServiceCollection().AddDescribed();

            Assert.Equal(Described(scrutor), Described(lamina));
            Assert.Contains((typeof(StoreBase), (object?)null, typeof(SqlStore), ServiceLifetime.Transient), Described(lamina));
        }

        private static List<(Type Service, object? Key, Type? Implementation, ServiceLifetime Lifetime)> Described(IServiceCollection services) =>
        [
            .. services
                .Select(descriptor => (
                    descriptor.ServiceType,
                    descriptor.ServiceKey,
                    descriptor.IsKeyedService ? descriptor.KeyedImplementationType : descriptor.ImplementationType,
                    descriptor.Lifetime))
                .OrderBy(registration => registration.ToString(), StringComparer.Ordinal),
        ];
    }
}
