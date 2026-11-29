using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>The classes one <c>[Scan]</c> selects, with the <c>AssignableTo</c> types they were selected by.</summary>
internal sealed record ScanSelection(
    IReadOnlyList<INamedTypeSymbol> Types,
    IReadOnlyList<INamedTypeSymbol> AssignableTargets,
    IReadOnlyList<INamedTypeSymbol> ObsoleteAsError);

/// <summary>Applies a <c>[Scan]</c>'s filters to the types of the assemblies it reads.</summary>
internal sealed class ScanCandidates(
    Compilation compilation,
    TypeCatalog catalog,
    ObsoleteAsError obsoleteAsError,
    INamedTypeSymbol within,
    CancellationToken cancellationToken)
{
    public ScanSelection Select(ScanRule rule)
    {
        var filter = new ScanFilter(rule);
        List<INamedTypeSymbol> matches =
        [
            .. ScanAssemblies.Of(rule, compilation)
                .SelectMany(catalog.TypesIn)
                .Concat(ScanAssemblies.ListedTypes(rule))
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
                .Where(type =>
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    return type.IsNameableWithin(compilation, within) && filter.Matches(type);
                }),
        ];

        return new ScanSelection(
            [.. matches.Where(type => !obsoleteAsError.Contains(type))],
            filter.AssignableTargets,
            [.. matches.Where(obsoleteAsError.Contains)]);
    }
}
