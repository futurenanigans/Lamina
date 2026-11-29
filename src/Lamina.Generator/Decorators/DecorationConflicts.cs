using System;
using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Emission;
using Lamina.Generator.Reporting;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Decorators;

/// <summary>Finds services decorated by more than one attribute of a registration method.</summary>
internal static class DecorationConflicts
{
    // Two attributes decorating one service would take their order from the order attributes are read back in, which
    // nothing specifies for attributes read from metadata. An open generic service and its closed forms share registrations.
    // test: {"project":"../../tests/Lamina.Generator.Tests/Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.DiagnosticTests.InvalidDeclarationIsReportedAtBuildTime(System.String,System.String)"}
    public static void Report(IEnumerable<DecorateRule> decorations, string owner, List<Diagnostic> diagnostics)
    {
        var attributesByService = new Dictionary<(ISymbol Service, string? Key), DecoratingAttributes>(new ServiceKeyComparer());

        foreach (DecorateRule rule in decorations)
        {
            if (rule.ServiceType is not { } service)
            {
                continue;
            }

            (ISymbol, string?) key = (service.OriginalDefinition, rule.Named(AttributeMembers.ServiceKey).ToCSharpExpression());
            if (!attributesByService.TryGetValue(key, out DecoratingAttributes? attributes))
            {
                attributes = new DecoratingAttributes();
                attributesByService[key] = attributes;
            }

            attributes.Add(rule, service);
        }

        diagnostics.AddRange(attributesByService.Values
            .SelectMany(attributes => attributes.Conflicting())
            .Select(conflict => Diagnostic.Create(Diagnostics.ConflictingDecorations, conflict.Rule.Location, conflict.Service.Short(), owner)));
    }

    /// <summary>The attributes that decorate forms of one generic definition, or one non-generic service, under one
    /// key. The links of a chain count as the one attribute they were read from.</summary>
    private sealed class DecoratingAttributes
    {
        private readonly HashSet<int> _occurrences = new();
        private readonly List<(DecorateRule Rule, INamedTypeSymbol Service)> _attributes = new();
        private readonly Dictionary<INamedTypeSymbol, int> _attributesPerForm = new(SymbolEqualityComparer.Default);
        private int _onOpenDefinition;

        public void Add(DecorateRule rule, INamedTypeSymbol service)
        {
            if (!_occurrences.Add(rule.Occurrence))
            {
                return;
            }

            _attributes.Add((rule, service));
            _attributesPerForm[service] = _attributesPerForm.TryGetValue(service, out int count) ? count + 1 : 1;
            if (service.IsOpenGenericDefinition())
            {
                _onOpenDefinition++;
            }
        }

        // An attribute on the open definition shares registrations with every other attribute here. Two different
        // closed forms of the definition have disjoint registrations.
        // test: {"project":"../../tests/Lamina.Generator.Tests/Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.DiagnosticTests.DecoratorsOfDifferentClosedFormsOfOneGenericServiceDoNotConflict"}
        public IEnumerable<(DecorateRule Rule, INamedTypeSymbol Service)> Conflicting() =>
            _attributes.Count > 1
                ? _attributes.Where(attribute => _onOpenDefinition > 0 || _attributesPerForm[attribute.Service] > 1)
                : [];
    }

    private sealed class ServiceKeyComparer : IEqualityComparer<(ISymbol Service, string? Key)>
    {
        public bool Equals((ISymbol Service, string? Key) x, (ISymbol Service, string? Key) y) =>
            SymbolEqualityComparer.Default.Equals(x.Service, y.Service) && string.Equals(x.Key, y.Key, StringComparison.Ordinal);

        public int GetHashCode((ISymbol Service, string? Key) obj) =>
            (SymbolEqualityComparer.Default.GetHashCode(obj.Service) * 397) ^ StringComparer.Ordinal.GetHashCode(obj.Key ?? string.Empty);
    }
}
