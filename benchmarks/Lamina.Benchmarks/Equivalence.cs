using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Benchmarks;

/// <summary>Checks before a benchmark runs that every library under comparison registered the same handlers, so a
/// faster result cannot come from registering less.</summary>
internal static class Equivalence
{
    private const int HandlerCount = 100;

    public static void Require(string library, IServiceCollection services, Type handlerInterface, bool decorated)
    {
        Type[] messages = [.. handlerInterface.Assembly.GetTypes().Where(type => type.Name.StartsWith("Message", StringComparison.Ordinal))];
        int registered = services.Count(descriptor => descriptor.ServiceType.IsGenericType
            && descriptor.ServiceType.GetGenericTypeDefinition() == handlerInterface
            && descriptor.ServiceKey is null);

        if (messages.Length != HandlerCount || registered != HandlerCount)
        {
            throw new InvalidOperationException($"{library} registered {registered} handlers over {messages.Length} messages; expected {HandlerCount}.");
        }

        using ServiceProvider provider = services.BuildServiceProvider();
        foreach (Type message in messages)
        {
            Type service = handlerInterface.MakeGenericType(message);
            object handler = provider.GetRequiredService(service);
            int expected = int.Parse(message.Name.AsSpan("Message".Length), provider: null) + (decorated ? 1 : 0);
            object? result = service.GetMethod("Handle")?.Invoke(handler, [Activator.CreateInstance(message)]);
            bool wrapped = handler.GetType().IsGenericType && handler.GetType().GetGenericTypeDefinition() == typeof(WrappingHandler<>);

            if (result is not int value || value != expected || wrapped != decorated)
            {
                throw new InvalidOperationException($"{library} resolved {handler.GetType()} for {message.Name}, which returned {result}; expected {expected}.");
            }

            if (ReferenceEquals(handler, provider.GetRequiredService(service)))
            {
                throw new InvalidOperationException($"{library} registered {message.Name}'s handler with a lifetime other than transient.");
            }
        }
    }
}
