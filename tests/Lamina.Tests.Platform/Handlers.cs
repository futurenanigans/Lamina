namespace Lamina.Tests.Platform;

public interface IQueryHandler<in TRequest, TResponse>
    where TResponse : class;

public interface ICommandHandler<in TRequest, TResponse>;

public interface ICommandHandler<in TRequest>;

public interface ICacheableRequest;

public sealed class Clock;
