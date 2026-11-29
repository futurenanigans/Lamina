using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Lamina.Generator.Reporting;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Rules;

/// <summary>Flattens a method's attributes, and those of every type it includes, into rules.</summary>
/// <remarks>An included profile's rules take the place of its <c>[Include]</c>. A chain becomes one rule per decorator,
/// innermost first, because each decoration wraps what is registered when it runs.</remarks>
internal sealed class RuleReader
{
    private readonly Compilation _compilation;
    private readonly LaminaAttributes _attributes;
    private readonly List<Diagnostic> _diagnostics;
    private readonly CancellationToken _cancellationToken;
    private readonly ImmutableArray<Rule>.Builder _rules = ImmutableArray.CreateBuilder<Rule>();
    private readonly HashSet<INamedTypeSymbol> _including = new(SymbolEqualityComparer.Default);
    private int _occurrence;

    private RuleReader(Compilation compilation, LaminaAttributes attributes, List<Diagnostic> diagnostics, CancellationToken cancellationToken)
    {
        _compilation = compilation;
        _attributes = attributes;
        _diagnostics = diagnostics;
        _cancellationToken = cancellationToken;
    }

    public static ImmutableArray<Rule> Read(
        IMethodSymbol method,
        Compilation compilation,
        LaminaAttributes attributes,
        List<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        var reader = new RuleReader(compilation, attributes, diagnostics, cancellationToken);
        reader.ReadFrom(method, method.ContainingType.Short(), method.Locations.FirstOrDefault() ?? Location.None, included: false);

        return reader._rules.ToImmutable();
    }

    private void ReadFrom(ISymbol holder, string origin, Location fallback, bool included)
    {
        foreach (AttributeData attribute in holder.GetAttributes())
        {
            RuleAttribute kind = _attributes.KindOf(attribute);
            if (kind == RuleAttribute.None)
            {
                continue;
            }

            Location location = attribute.LocationWithin(_compilation, fallback, _cancellationToken);
            switch (kind)
            {
                case RuleAttribute.Scan:
                    _rules.Add(new ScanRule(attribute, location, origin, included, holder as INamedTypeSymbol ?? holder.ContainingType));
                    break;
                case RuleAttribute.Decorate or RuleAttribute.TryDecorate:
                    ReadDecorate(attribute, location, origin, required: kind == RuleAttribute.Decorate);
                    break;
                case RuleAttribute.DecorateChain or RuleAttribute.TryDecorateChain:
                    ReadChain(attribute, location, origin, required: kind == RuleAttribute.DecorateChain);
                    break;
                case RuleAttribute.Include:
                    ReadInclude(attribute, location);
                    break;
            }
        }
    }

    private void ReadDecorate(AttributeData attribute, Location location, string origin, bool required)
    {
        var decoration = new Decoration(
            TypeArgument(attribute, 0),
            TypeArgument(attribute, 1),
            required,
            required ? "Decorate" : "TryDecorate",
            ++_occurrence);

        _rules.Add(new DecorateRule(attribute, location, origin, decoration));
    }

    private void ReadChain(AttributeData attribute, Location location, string origin, bool required)
    {
        ImmutableArray<TypedConstant> listed = attribute.ConstructorArguments.Length > 1 && !attribute.ConstructorArguments[1].IsNull
            ? attribute.ConstructorArguments[1].Values
            : [];
        List<INamedTypeSymbol> decorators = [.. listed.Select(value => value.Value).OfType<INamedTypeSymbol>().Select(type => type.Normalize())];
        if (decorators.Count == 0 || decorators.Count != listed.Length)
        {
            _diagnostics.Add(Diagnostic.Create(Diagnostics.EmptyDecoratorChain, location));
            return;
        }

        string name = required ? "DecorateChain" : "TryDecorateChain";
        int occurrence = ++_occurrence;

        for (int i = decorators.Count - 1; i >= 0; i--)
        {
            string position = i == 0 ? "outermost" : i == decorators.Count - 1 ? "innermost" : $"{i + 1}";
            var decoration = new Decoration(
                TypeArgument(attribute, 0),
                decorators[i],
                required,
                $"{name}, {position} of {decorators.Count}",
                occurrence);

            _rules.Add(new DecorateRule(attribute, location, origin, decoration));
        }
    }

    private void ReadInclude(AttributeData attribute, Location location)
    {
        if (attribute.ConstructorArguments.FirstOrDefault().Value is not INamedTypeSymbol profile)
        {
            return;
        }

        if (!_including.Add(profile))
        {
            _diagnostics.Add(Diagnostic.Create(Diagnostics.IncludeCycle, location, profile.Short()));
            return;
        }

        ReadFrom(profile, profile.Short(), location, included: true);
        _including.Remove(profile);
    }

    private static INamedTypeSymbol? TypeArgument(AttributeData attribute, int index) =>
        attribute.ConstructorArguments.Length > index
            ? (attribute.ConstructorArguments[index].Value as INamedTypeSymbol)?.Normalize()
            : null;
}
