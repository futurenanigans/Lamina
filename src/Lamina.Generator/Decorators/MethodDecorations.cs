using System.Collections.Generic;
using System.Threading;
using Lamina.Generator.Emission;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>Plans the decorations of a registration method in the order its attributes declare them.</summary>
internal sealed class MethodDecorations(Compilation compilation, TypeCatalog catalog, CancellationToken cancellationToken)
{
    private readonly KeyedParameters _keyed = new(compilation);

    public IReadOnlyList<Block> Plan(
        IReadOnlyList<DecorateRule> decorations,
        IMethodSymbol method,
        ClosedFormSources sources,
        List<Diagnostic> diagnostics)
    {
        INamedTypeSymbol within = method.ContainingType;
        DecorationConflicts.Report(decorations, $"{within.Short()}.{method.Name}", diagnostics);

        var nameable = new NameableTypes(compilation, within, diagnostics);
        var planner = new DecoratorPlanner(
            new ClosedServices(catalog, nameable, diagnostics),
            nameable,
            new DecoratorShapeReader(nameable, new DecoratorConstructors(compilation, _keyed, within, diagnostics), diagnostics),
            new DecoratorFactoryWriter(compilation, _keyed),
            diagnostics);
        var plans = new List<Block>();
        foreach (DecorateRule decoration in decorations)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (planner.Plan(decoration, sources) is { } plan)
            {
                plans.Add(plan);
            }
        }

        return plans;
    }
}
