using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Symbols;

/// <summary>Recognises a constructor parameter that resolves a service through <c>IEnumerable&lt;T&gt;</c>,
/// <c>Lazy&lt;T&gt;</c> or <c>Func&lt;T&gt;</c>.</summary>
internal sealed class ServiceWrappers(Compilation compilation)
{
    private readonly INamedTypeSymbol _enumerable = compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T);
    private readonly INamedTypeSymbol? _lazy = compilation.GetTypeByMetadataName("System.Lazy`1");
    private readonly INamedTypeSymbol? _func = compilation.GetTypeByMetadataName("System.Func`1");

    public bool Wraps(ITypeSymbol type, ITypeSymbol service) =>
        type is INamedTypeSymbol { TypeArguments.Length: 1 } wrapper
        && SymbolEqualityComparer.Default.Equals(wrapper.TypeArguments[0], service)
        && (SymbolEqualityComparer.Default.Equals(wrapper.OriginalDefinition, _enumerable)
            || SymbolEqualityComparer.Default.Equals(wrapper.OriginalDefinition, _lazy)
            || SymbolEqualityComparer.Default.Equals(wrapper.OriginalDefinition, _func));
}
