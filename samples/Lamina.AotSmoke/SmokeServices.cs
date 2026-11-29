using Microsoft.Extensions.DependencyInjection;

namespace Lamina.AotSmoke;

internal interface IGreeter
{
    string Greet();
}

internal sealed class PlainGreeter : IGreeter
{
    public string Greet() => "hello";
}

internal sealed class ExclaimingGreeter(IGreeter inner) : IGreeter
{
    public string Greet() => $"{inner.Greet()}!";
}

internal interface IPipeline
{
    string Run();
}

internal sealed class CorePipeline : IPipeline
{
    public string Run() => "core";
}

internal sealed class ValidatingPipeline(IPipeline inner) : IPipeline
{
    public string Run() => $"validate({inner.Run()})";
}

internal sealed class CachingPipeline(IPipeline inner) : IPipeline
{
    public string Run() => $"cache({inner.Run()})";
}

internal interface IChime
{
    string Ring();
}

internal sealed class BellChime : IChime
{
    public string Ring() => "ding";
}

internal sealed class EchoingChime(IChime inner) : IChime
{
    public string Ring() => $"{inner.Ring()} {inner.Ring()}";
}

internal interface IRepository<T>
{
    string Describe();
}

internal sealed class Repository<T> : IRepository<T>
{
    public string Describe() => $"repository of {typeof(T).Name}";
}

internal sealed class LongRepository : IRepository<long>
{
    public string Describe() => "registered by hand";
}

internal interface IHandler<T>
{
    string Handle(T message);
}

internal sealed class TextHandler : IHandler<string>
{
    public string Handle(string message) => $"text {message}";
}

internal sealed class CountHandler : IHandler<int>
{
    public string Handle(int message) => $"count {message}";
}

internal sealed class TracingHandler<T>(IHandler<T> inner) : IHandler<T>
{
    public string Handle(T message) => $"trace({inner.Handle(message)})";
}

internal static class SmokeKeys
{
    public const string Loud = "loud";
}

internal static partial class SmokeRegistrations
{
    [Scan(AssignableTo = typeof(IGreeter))]
    [Scan(AssignableTo = typeof(IPipeline), Lifetime = ServiceLifetime.Scoped)]
    [Scan(AssignableTo = typeof(IChime), ServiceKey = SmokeKeys.Loud, Lifetime = ServiceLifetime.Singleton)]
    [Scan(AssignableTo = typeof(IRepository<>), As = RegisterAs.ImplementedInterfaces, NotTypeNameFilter = "*.LongRepository")]
    [Scan(AssignableTo = typeof(IHandler<>), As = RegisterAs.ImplementedInterfaces)]
    [Decorate(typeof(IGreeter), typeof(ExclaimingGreeter))]
    [DecorateChain(typeof(IPipeline), typeof(CachingPipeline), typeof(ValidatingPipeline))]
    [Decorate(typeof(IChime), typeof(EchoingChime), ServiceKey = SmokeKeys.Loud)]
    [Decorate(typeof(IHandler<>), typeof(TracingHandler<>))]
    public static partial IServiceCollection AddSmoke(this IServiceCollection services);
}
