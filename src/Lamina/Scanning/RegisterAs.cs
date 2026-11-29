namespace Lamina;

/// <summary>The service types a <see cref="ScanAttribute"/> registers each selected class as.</summary>
public enum RegisterAs
{
    /// <summary>The <see cref="ScanAttribute.AssignableTo"/> and <see cref="ScanAttribute.AssignableToAny"/> types the
    /// class is assignable to, or the class itself when the scan sets neither.</summary>
    Default = 0,
    /// <summary>The class itself.</summary>
    Self = 1,
    /// <summary>Every interface the class implements, except <c>IEnumerable</c>, <c>IEnumerable&lt;T&gt;</c>,
    /// <c>IDisposable</c> and <c>IAsyncDisposable</c>.</summary>
    ImplementedInterfaces = 2,
    /// <summary>The class itself and every interface <see cref="ImplementedInterfaces"/> registers. Each interface
    /// resolves through the class registration and gives the same instance, unless the class is an open
    /// generic.</summary>
    SelfWithInterfaces = 3,
    /// <summary>The implemented interface named <c>I</c> followed by the class name, with the same number of type
    /// parameters. A class without one is not registered.</summary>
    MatchingInterface = 4,
    /// <summary>The service types its <see cref="ServiceAttribute"/> and <see cref="ServiceAttribute{TService}"/>
    /// attributes name, each with the lifetime and key that attribute sets. A class also takes the attributes of its
    /// base classes, up to the nearest one marked <see cref="NotServiceAttribute"/>, and its own attribute replaces an
    /// inherited one for the same service type and key. A class that ends up with none is not registered.</summary>
    Attributes = 5,
}
