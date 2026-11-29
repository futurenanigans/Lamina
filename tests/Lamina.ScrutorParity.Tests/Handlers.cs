using Microsoft.Extensions.DependencyInjection;
using Lamina.ScrutorParity.Tests.HandlerDecorators;
using Lamina.ScrutorParity.Tests.Handlers;

namespace Lamina.ScrutorParity.Tests.Handlers
{
    public interface IHandler<T> : ILink;

    public sealed class Order;

    public sealed class OrderHandler : IHandler<Order>
    {
        public ILink? Inner => null;
    }

    public sealed class PriceHandler : IHandler<int>
    {
        public ILink? Inner => null;
    }
}

namespace Lamina.ScrutorParity.Tests.HandlerDecorators
{
    public sealed class LoggingHandler<T>(IHandler<T> inner) : IHandler<T>
    {
        public ILink? Inner => inner;
    }

    public sealed class StructHandler<T>(IHandler<T> inner) : IHandler<T>
        where T : struct
    {
        public ILink? Inner => inner;
    }
}

namespace Lamina.ScrutorParity.Tests
{
    public static partial class HandlerDecorations
    {
        [Scan(AssignableTo = typeof(IHandler<>), InExactNamespacesOf = new[] { typeof(OrderHandler) }, As = RegisterAs.ImplementedInterfaces, Lifetime = ServiceLifetime.Scoped)]
        [Decorate(typeof(IHandler<>), typeof(LoggingHandler<>))]
        public static partial IServiceCollection AddLoggedHandlers(this IServiceCollection services);

        [Decorate(typeof(IHandler<>), typeof(StructHandler<>))]
        public static partial IServiceCollection AddStructHandling(this IServiceCollection services);
    }
}
