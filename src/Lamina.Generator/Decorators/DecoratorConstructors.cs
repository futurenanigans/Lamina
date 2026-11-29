using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>Picks the decorator constructor generated code calls, as <c>ActivatorUtilities</c> picks it for Scrutor at
/// run time: a constructor marked <c>[ActivatorUtilitiesConstructor]</c>, otherwise the longest one taking the
/// decorated service exactly once.</summary>
internal sealed class DecoratorConstructors(Compilation compilation, KeyedParameters keyed, INamedTypeSymbol within, List<Diagnostic> diagnostics)
{
    private readonly INamedTypeSymbol? _activatorUtilitiesConstructor =
        compilation.GetTypeByMetadataName("Microsoft.Extensions.DependencyInjection.ActivatorUtilitiesConstructorAttribute");

    private readonly DecoratorParameters _parameters = new(compilation, keyed, diagnostics);

    public IMethodSymbol? Choose(DecorateRule rule, INamedTypeSymbol decorator, INamedTypeSymbol inner)
    {
        List<IMethodSymbol> accessible = [.. decorator.InstanceConstructors.Where(constructor => compilation.IsSymbolAccessibleWithin(constructor, within))];
        List<IMethodSymbol> marked = [.. accessible.Where(constructor =>
            constructor.GetAttributes().Any(attribute => attribute.Is(_activatorUtilitiesConstructor)))];
        List<IMethodSymbol> candidates = [.. (marked.Count > 0 ? marked : accessible).Where(constructor =>
            constructor.Parameters.Count(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, inner)) == 1)];

        if (candidates.Count == 0)
        {
            Report(Diagnostics.DecoratorHasNoInnerParameter, rule.Location, decorator.Short(), inner.Short());
            return null;
        }

        int longest = candidates.Max(constructor => constructor.Parameters.Length);
        List<IMethodSymbol> chosen = [.. candidates.Where(constructor => constructor.Parameters.Length == longest)];
        if (chosen.Count > 1 || marked.Count > 1)
        {
            Report(Diagnostics.AmbiguousDecoratorConstructor, rule.Location, decorator.Short());
            return null;
        }

        return _parameters.AreSupported(rule, decorator, chosen[0], inner) ? chosen[0] : null;
    }

    private void Report(DiagnosticDescriptor descriptor, Location location, params object[] arguments) =>
        diagnostics.Add(Diagnostic.Create(descriptor, location, arguments));
}
