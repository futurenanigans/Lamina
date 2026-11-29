using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Rules;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>The decorator types named by a decoration attribute that a registration method of the compilation reads,
/// on the method itself or on a profile it includes.</summary>
internal sealed class NamedDecorators(IEnumerable<DecorateRule> decorations)
{
    private readonly HashSet<INamedTypeSymbol> _named = new(
        decorations
            .Select(rule => rule.DecoratorType?.OriginalDefinition)
            .OfType<INamedTypeSymbol>(),
        SymbolEqualityComparer.Default);

    public bool Contains(INamedTypeSymbol type) => _named.Contains(type.OriginalDefinition);
}
