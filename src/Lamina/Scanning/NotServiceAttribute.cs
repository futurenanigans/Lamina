namespace Lamina;

/// <summary>Keeps a scan with <see cref="RegisterAs.Attributes"/> from registering the class it is applied to, whatever
/// <see cref="ServiceAttribute"/> its base classes carry. A class derived from it takes nothing from it or from the
/// classes above it, and is registered only by a <see cref="ServiceAttribute"/> of its own.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class NotServiceAttribute : Attribute;
