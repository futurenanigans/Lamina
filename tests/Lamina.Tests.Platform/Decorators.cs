namespace Lamina.Tests.Platform;

public interface IDecorates
{
    object Inner { get; }
}

public sealed class ValidationQueryDecorator<TRequest, TResponse>(IQueryHandler<TRequest, TResponse> inner)
    : IQueryHandler<TRequest, TResponse>, IDecorates
    where TResponse : class
{
    public object Inner => inner;
}

public sealed class AuthorizationQueryDecorator<TRequest, TResponse>(IQueryHandler<TRequest, TResponse> inner, Clock clock)
    : IQueryHandler<TRequest, TResponse>, IDecorates
    where TResponse : class
{
    public object Inner => inner;

    public Clock Clock { get; } = clock;
}

/// <summary>Applies only to cacheable requests, so its constraint excludes some closed handler types.</summary>
public sealed class CachingQueryDecorator<TRequest, TResponse>(IQueryHandler<TRequest, TResponse> inner)
    : IQueryHandler<TRequest, TResponse>, IDecorates
    where TRequest : ICacheableRequest
    where TResponse : class
{
    public object Inner => inner;
}

public sealed class ValidationCommandDecorator<TRequest, TResponse>(ICommandHandler<TRequest, TResponse> inner)
    : ICommandHandler<TRequest, TResponse>, IDecorates
{
    public object Inner => inner;
}

public sealed class TransactionalCommandDecorator<TRequest, TResponse>(ICommandHandler<TRequest, TResponse> inner)
    : ICommandHandler<TRequest, TResponse>, IDecorates
{
    public object Inner => inner;
}

public sealed class ValidationCommandDecorator<TRequest>(ICommandHandler<TRequest> inner) : ICommandHandler<TRequest>, IDecorates
{
    public object Inner => inner;
}
