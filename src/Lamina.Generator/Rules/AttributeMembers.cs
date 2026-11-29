namespace Lamina.Generator.Rules;

/// <summary>The named arguments of the Lamina attributes, as the runtime library declares them, and the constructor
/// parameter names the service attributes of Lamina and Scrutor share.</summary>
internal static class AttributeMembers
{
    public const string FromAssemblyOf = nameof(FromAssemblyOf);
    public const string FromAssemblyDependenciesOf = nameof(FromAssemblyDependenciesOf);
    public const string FromTypes = nameof(FromTypes);
    public const string AssemblyNameFilter = nameof(AssemblyNameFilter);
    public const string PublicOnly = nameof(PublicOnly);
    public const string AssignableTo = nameof(AssignableTo);
    public const string AssignableToAny = nameof(AssignableToAny);
    public const string NotAssignableTo = nameof(NotAssignableTo);
    public const string WithAttribute = nameof(WithAttribute);
    public const string WithoutAttribute = nameof(WithoutAttribute);
    public const string InNamespaces = nameof(InNamespaces);
    public const string InNamespacesOf = nameof(InNamespacesOf);
    public const string InExactNamespaces = nameof(InExactNamespaces);
    public const string InExactNamespacesOf = nameof(InExactNamespacesOf);
    public const string NotInNamespaces = nameof(NotInNamespaces);
    public const string NotInNamespacesOf = nameof(NotInNamespacesOf);
    public const string TypeNameFilter = nameof(TypeNameFilter);
    public const string NotTypeNameFilter = nameof(NotTypeNameFilter);
    public const string As = nameof(As);
    public const string AsTypes = nameof(AsTypes);
    public const string NotAsInterfaces = nameof(NotAsInterfaces);
    public const string Lifetime = nameof(Lifetime);
    public const string ServiceKey = nameof(ServiceKey);
    public const string Strategy = nameof(Strategy);
    public const string Handler = nameof(Handler);
    public const string WhenRegistered = nameof(WhenRegistered);
}
