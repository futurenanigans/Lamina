using Microsoft.Extensions.DependencyInjection;

namespace Lamina;

/// <summary>Registers the concrete, non-static classes its filters select. A scan that names no source reads the
/// assembly that declares the registration method.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class ScanAttribute : Attribute
{
    /// <summary>Scans the assembly that declares this type.</summary>
    public Type? FromAssemblyOf { get; set; }

    /// <summary>Scans the assembly that declares this type and every assembly it references.</summary>
    public Type? FromAssemblyDependenciesOf { get; set; }

    /// <summary>Scans these classes, in addition to any assembly the scan names. When the scan names no assembly it
    /// reads only these classes, and the filters still apply to them.</summary>
    public Type[]? FromTypes { get; set; }

    /// <summary>Scans each assembly whose name matches, out of the assembly that declares the registration method and
    /// the assemblies it references. <c>*</c> matches any run of characters and <c>,</c> separates
    /// alternatives.</summary>
    public string? AssemblyNameFilter { get; set; }

    /// <summary>Leaves out classes that are not public. Defaults to <see langword="false"/>.</summary>
    public bool PublicOnly { get; set; }

    /// <summary>Selects classes assignable to this interface or base class, or to any closed form of it when it is an
    /// open generic. Under <see cref="RegisterAs.Default"/> each class is registered as this type.</summary>
    public Type? AssignableTo { get; set; }

    /// <summary>Selects classes assignable to at least one of these types or to <see cref="AssignableTo"/>. Under
    /// <see cref="RegisterAs.Default"/> each class is registered as the ones it is assignable to.</summary>
    public Type[]? AssignableToAny { get; set; }

    /// <summary>Leaves out classes assignable to this type.</summary>
    public Type? NotAssignableTo { get; set; }

    /// <summary>Selects classes that carry this attribute, on the class itself or on a base class when the attribute is
    /// inherited.</summary>
    public Type? WithAttribute { get; set; }

    /// <summary>Leaves out classes that carry this attribute, on the class itself or on a base class when the attribute
    /// is inherited.</summary>
    public Type? WithoutAttribute { get; set; }

    /// <summary>Selects classes in any of these namespaces or in their child namespaces.</summary>
    public string[]? InNamespaces { get; set; }

    /// <summary>Selects classes in the namespace of any of these types or in its child namespaces.</summary>
    public Type[]? InNamespacesOf { get; set; }

    /// <summary>Selects classes declared directly in one of these namespaces, not in their child namespaces.</summary>
    public string[]? InExactNamespaces { get; set; }

    /// <summary>Selects classes declared directly in the namespace of one of these types, not in its child
    /// namespaces.</summary>
    public Type[]? InExactNamespacesOf { get; set; }

    /// <summary>Leaves out classes in any of these namespaces or in their child namespaces.</summary>
    public string[]? NotInNamespaces { get; set; }

    /// <summary>Leaves out classes in the namespace of any of these types or in its child namespaces.</summary>
    public Type[]? NotInNamespacesOf { get; set; }

    /// <summary>Selects classes whose namespace-qualified name, without type arguments, matches. <c>*</c> matches any
    /// run of characters and <c>,</c> separates alternatives.</summary>
    public string? TypeNameFilter { get; set; }

    /// <summary>Leaves out classes whose namespace-qualified name, without type arguments, matches. <c>*</c> matches
    /// any run of characters and <c>,</c> separates alternatives.</summary>
    public string? NotTypeNameFilter { get; set; }

    /// <summary>The service types each selected class is registered as. Defaults to
    /// <see cref="RegisterAs.Default"/>.</summary>
    public RegisterAs As { get; set; }

    /// <summary>Registers each selected class as these service types, in place of <see cref="As"/>. A class that is not
    /// assignable to one of them is a build error.</summary>
    public Type[]? AsTypes { get; set; }

    /// <summary>Removes these interfaces from the service types that <see cref="RegisterAs.ImplementedInterfaces"/>,
    /// <see cref="RegisterAs.SelfWithInterfaces"/> and <see cref="RegisterAs.MatchingInterface"/> register, without
    /// leaving out any class. An open generic interface removes every closed form of it.</summary>
    public Type[]? NotAsInterfaces { get; set; }

    /// <summary>The lifetime of each registration. Defaults to <see cref="ServiceLifetime.Transient"/>.</summary>
    public ServiceLifetime Lifetime { get; set; } = ServiceLifetime.Transient;

    /// <summary>Registers each service as a keyed service under this key, which is any attribute constant other than an
    /// array. Defaults to <see langword="null"/>, which registers unkeyed services.</summary>
    public object? ServiceKey { get; set; }

    /// <summary>What the scan does when earlier registrations are already in the collection. Defaults to
    /// <see cref="RegistrationStrategy.Append"/>.</summary>
    public RegistrationStrategy Strategy { get; set; }

    /// <summary>The name of a static void method on the type that declares the scan, with one type parameter and one
    /// <see cref="IServiceCollection"/> parameter, which the scan calls once per selected class in place of registering
    /// it. Setting it together with <see cref="As"/>, <see cref="AsTypes"/>, <see cref="NotAsInterfaces"/>,
    /// <see cref="Lifetime"/>, <see cref="ServiceKey"/> or <see cref="Strategy"/> is a build error.</summary>
    public string? Handler { get; set; }
}
