using System;
using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>Where a decoration of an open generic service finds the closed forms to decorate: the assemblies the
/// method's scans read, with the declaring one, and the services those scans registered.</summary>
internal sealed record ClosedFormSources(IReadOnlyList<IAssemblySymbol> Assemblies, IReadOnlyList<INamedTypeSymbol> Registered);

/// <summary>The closed service types a decoration applies to. An open generic service is decorated in every closed
/// form a scanned type implements or an earlier scan registered.</summary>
internal sealed class ClosedServices(TypeCatalog catalog, NameableTypes nameable, List<Diagnostic> diagnostics)
{
    public IReadOnlyList<INamedTypeSymbol> Of(DecorateRule rule, DecoratorShape shape, ClosedFormSources sources)
    {
        List<INamedTypeSymbol> closedServices = shape.Service.IsOpenGenericDefinition()
            ? ClosedForms(shape.Service, sources)
            : [shape.Service];

        if (closedServices.Count == 0 && rule.Required)
        {
            diagnostics.Add(Diagnostic.Create(Diagnostics.NothingToDecorate, rule.Location, shape.Service.Short(), shape.Decorator.Short()));
        }

        return closedServices;
    }

    private List<INamedTypeSymbol> ClosedForms(INamedTypeSymbol service, ClosedFormSources sources) =>
        [
            .. sources.Registered
                .Where(candidate => SymbolEqualityComparer.Default.Equals(candidate.OriginalDefinition, service))
                .Concat(sources.Assemblies.SelectMany(assembly => catalog.ClosedFormsIn(assembly, service)))
                .Where(closed => !closed.ContainsTypeParameters() && nameable.Contains(closed))
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
                .OrderBy(closed => closed.ToDisplayString(), StringComparer.Ordinal),
        ];
}
