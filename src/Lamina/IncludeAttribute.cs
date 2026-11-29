namespace Lamina;

/// <summary>Applies the <see cref="ScanAttribute"/> and decoration attributes a profile type carries, in place of this
/// attribute. The profile's scans read the assembly that includes it.</summary>
/// <param name="registrations">The profile type that carries the attributes.</param>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class IncludeAttribute(Type registrations) : Attribute
{
    /// <summary>The profile type whose attributes are applied.</summary>
    public Type Registrations { get; } = registrations;
}
