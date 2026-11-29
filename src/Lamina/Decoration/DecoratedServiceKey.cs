namespace Lamina;

internal sealed class DecoratedServiceKey(Type serviceType, object? originalKey)
{
    public Type ServiceType { get; } = serviceType;

    public object? OriginalKey { get; } = originalKey;

    public override string ToString() => $"{OriginalKey ?? "(unkeyed)"} (decorated)";
}
