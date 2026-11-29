using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>The interfaces a scanned class registers as under <c>ImplementedInterfaces</c>, <c>SelfWithInterfaces</c>
/// and <c>MatchingInterface</c>.</summary>
/// <remarks><c>IEnumerable</c>, <c>IDisposable</c> and <c>IAsyncDisposable</c> are never registered this way. An open
/// generic class keeps only the interfaces the container can close over its own type parameters, as open
/// definitions.</remarks>
internal sealed class ServiceInterfaces(Compilation compilation)
{
    private readonly INamedTypeSymbol _enumerable = compilation.GetSpecialType(SpecialType.System_Collections_IEnumerable);
    private readonly INamedTypeSymbol _genericEnumerable = compilation.GetSpecialType(SpecialType.System_Collections_Generic_IEnumerable_T);
    private readonly INamedTypeSymbol _disposable = compilation.GetSpecialType(SpecialType.System_IDisposable);
    private readonly INamedTypeSymbol? _asyncDisposable = compilation.GetTypeByMetadataName("System.IAsyncDisposable");

    public IEnumerable<INamedTypeSymbol> Of(INamedTypeSymbol type) =>
        type.AllInterfaces
            .Where(candidate => !IsNeverRegistered(candidate))
            .Where(candidate => !type.IsOpenGenericDefinition() || ServiceTypeResolver.ClosesOverOwnParameters(type, candidate))
            .Select(candidate => type.IsOpenGenericDefinition() ? candidate.OriginalDefinition : candidate);

    public IEnumerable<INamedTypeSymbol> Matching(INamedTypeSymbol type)
    {
        string name = "I" + type.Name;

        return Of(type).Where(candidate => candidate.Name == name && candidate.Arity == type.Arity).Take(1);
    }

    private bool IsNeverRegistered(INamedTypeSymbol type) =>
        SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, _genericEnumerable)
        || SymbolEqualityComparer.Default.Equals(type, _enumerable)
        || SymbolEqualityComparer.Default.Equals(type, _disposable)
        || SymbolEqualityComparer.Default.Equals(type, _asyncDisposable);
}
