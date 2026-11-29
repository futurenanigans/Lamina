using Microsoft.Extensions.DependencyInjection;
using Lamina.Tests.Platform;
using Xunit;

namespace Lamina.Tests.Pipeline;

public sealed record CachedQuery : ICacheableRequest;

public sealed record PlainQuery;

public sealed record Created;

public sealed record CreateCommand;

public sealed record DeleteCommand;

public sealed class CachedQueryHandler : IQueryHandler<CachedQuery, Created>;

public sealed class PlainQueryHandler : IQueryHandler<PlainQuery, Created>;

public sealed class CreateCommandHandler : ICommandHandler<CreateCommand, Created>;

public sealed class DeleteCommandHandler : ICommandHandler<DeleteCommand>;

/// <summary>An application's own decorator in the scanned assembly, which the pipeline's scan must not take for a handler.</summary>
public sealed class AuditQueryDecorator<TRequest, TResponse>(IQueryHandler<TRequest, TResponse> inner)
    : IQueryHandler<TRequest, TResponse>, IDecorates
    where TResponse : class
{
    public AuditQueryDecorator(Func<IQueryHandler<TRequest, TResponse>> innerFactory)
        : this(innerFactory())
    {
    }

    public object Inner => inner;
}

public static partial class PipelineRegistrations
{
    [Include(typeof(HandlerPipeline))]
    public static partial IServiceCollection AddHandlerPipeline(this IServiceCollection services);

    [Scan(AssignableTo = typeof(ICacheableRequest), As = RegisterAs.SelfWithInterfaces, Lifetime = ServiceLifetime.Singleton)]
    public static partial IServiceCollection AddCacheableRequests(this IServiceCollection services);
}

/// <summary>The pipeline is declared in another assembly, so its chains are read back from attribute metadata.</summary>
public class PipelineTests
{
    public static TheoryData<Type, Type[]> Chains => new()
    {
        {
            typeof(IQueryHandler<CachedQuery, Created>),
            [typeof(ValidationQueryDecorator<,>), typeof(AuthorizationQueryDecorator<,>), typeof(CachingQueryDecorator<,>), typeof(CachedQueryHandler)]
        },
        {
            typeof(IQueryHandler<PlainQuery, Created>),
            [typeof(ValidationQueryDecorator<,>), typeof(AuthorizationQueryDecorator<,>), typeof(PlainQueryHandler)]
        },
        {
            typeof(ICommandHandler<CreateCommand, Created>),
            [typeof(ValidationCommandDecorator<,>), typeof(TransactionalCommandDecorator<,>), typeof(CreateCommandHandler)]
        },
        {
            typeof(ICommandHandler<DeleteCommand>),
            [typeof(ValidationCommandDecorator<>), typeof(DeleteCommandHandler)]
        },
    };

    [Theory]
    [MemberData(nameof(Chains))]
    public void IncludedPipelineWrapsEachHandlerLastDecoratorOutermost(Type serviceType, Type[] expected)
    {
        using ServiceProvider provider = BuildProvider();
        using IServiceScope scope = provider.CreateScope();

        Assert.Equal(expected, Chain(scope.ServiceProvider.GetRequiredService(serviceType)));
    }

    [Fact]
    public void DecoratedHandlerKeepsItsScopedLifetime()
    {
        using ServiceProvider provider = BuildProvider();
        using IServiceScope first = provider.CreateScope();
        using IServiceScope second = provider.CreateScope();

        object handler = first.ServiceProvider.GetRequiredService<IQueryHandler<PlainQuery, Created>>();

        Assert.Same(handler, first.ServiceProvider.GetRequiredService<IQueryHandler<PlainQuery, Created>>());
        Assert.NotSame(handler, second.ServiceProvider.GetRequiredService<IQueryHandler<PlainQuery, Created>>());
    }

    [Fact]
    public void DecoratorInTheScannedAssemblyIsNotRegisteredAsAHandler()
    {
        using ServiceProvider provider = BuildProvider();
        using IServiceScope scope = provider.CreateScope();

        Assert.Single(scope.ServiceProvider.GetServices<IQueryHandler<PlainQuery, Created>>());
    }

    [Fact]
    public void RecordScannedAsItselfWithInterfacesIsRegisteredAndForwardedTo()
    {
        using ServiceProvider provider = new ServiceCollection().AddCacheableRequests().BuildServiceProvider();

        Assert.Same(provider.GetRequiredService<CachedQuery>(), provider.GetRequiredService<ICacheableRequest>());
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<Clock>();
        services.AddHandlerPipeline();

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private static List<Type> Chain(object handler)
    {
        List<Type> chain = [];
        for (object? link = handler; link is not null; link = (link as IDecorates)?.Inner)
        {
            Type type = link.GetType();
            chain.Add(type.IsGenericType ? type.GetGenericTypeDefinition() : type);
        }

        return chain;
    }
}
