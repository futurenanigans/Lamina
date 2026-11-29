using Lamina.Benchmarks.Handlers;

namespace Lamina.Benchmarks;

public sealed class WrappingHandler<TMessage>(IHandler<TMessage> inner) : IHandler<TMessage>
{
    public IHandler<TMessage> Inner { get; } = inner;

    public int Handle(TMessage message) => Inner.Handle(message) + 1;
}
