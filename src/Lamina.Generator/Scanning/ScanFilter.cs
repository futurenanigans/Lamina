using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Lamina.Generator.Rules;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>The class filters of one <c>[Scan]</c>, read from the attribute once and applied to every candidate.</summary>
internal sealed class ScanFilter
{
    private readonly List<Func<INamedTypeSymbol, bool>> _conditions;

    public ScanFilter(ScanRule rule)
    {
        INamedTypeSymbol? assignableTo = rule.NamedType(AttributeMembers.AssignableTo);
        IReadOnlyList<INamedTypeSymbol> assignableToAny = rule.NamedTypes(AttributeMembers.AssignableToAny);
        AssignableTargets = assignableTo is null ? assignableToAny : [assignableTo, .. assignableToAny];

        _conditions = [.. TypeConditions(rule, AssignableTargets), .. NameConditions(rule)];
    }

    public IReadOnlyList<INamedTypeSymbol> AssignableTargets { get; }

    public static Regex? WildcardRegex(string? wildcard) =>
        wildcard is null
            ? null
            : new Regex(
                "^(" + string.Join("|", wildcard.Split(',').Select(part => Regex.Escape(part.Trim()).Replace(@"\*", ".*"))) + ")$",
                RegexOptions.CultureInvariant,
                TimeSpan.FromSeconds(1));

    // A class nested in a generic type carries the outer type's parameters, and the container closes an open generic
    // implementation positionally against a service of the same arity, so no service can close it.
    // test: {"project":"../../tests/Lamina.Generator.Tests/Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.EmissionTests.GenericClassNestedInAGenericClassIsNotRegisteredAgainstAServiceOfSmallerArity"}
    public bool Matches(INamedTypeSymbol type) =>
        type is { TypeKind: TypeKind.Class, IsAbstract: false, IsStatic: false, ContainingType: not { IsGenericType: true } }
        && _conditions.TrueForAll(condition => condition(type));

    private static IEnumerable<Func<INamedTypeSymbol, bool>> TypeConditions(ScanRule rule, IReadOnlyList<INamedTypeSymbol> assignableTargets)
    {
        if (rule.NamedBool(AttributeMembers.PublicOnly))
        {
            yield return type => type.IsEffectivelyPublic();
        }

        if (assignableTargets.Count > 0)
        {
            yield return type => assignableTargets.Any(type.IsAssignableTo);
        }

        if (rule.NamedType(AttributeMembers.NotAssignableTo) is { } notAssignableTo)
        {
            yield return type => !type.IsAssignableTo(notAssignableTo);
        }

        if (rule.NamedType(AttributeMembers.WithAttribute) is { } withAttribute)
        {
            yield return type => type.HasAttribute(withAttribute);
        }

        if (rule.NamedType(AttributeMembers.WithoutAttribute) is { } withoutAttribute)
        {
            yield return type => !type.HasAttribute(withoutAttribute);
        }
    }

    private static IEnumerable<Func<INamedTypeSymbol, bool>> NameConditions(ScanRule rule)
    {
        List<string> within = Namespaces(rule, AttributeMembers.InNamespaces, AttributeMembers.InNamespacesOf);
        List<string> exactly = Namespaces(rule, AttributeMembers.InExactNamespaces, AttributeMembers.InExactNamespacesOf);
        List<string> outside = Namespaces(rule, AttributeMembers.NotInNamespaces, AttributeMembers.NotInNamespacesOf);
        if (within.Count + exactly.Count + outside.Count > 0)
        {
            yield return type =>
            {
                string @namespace = type.NamespaceName();

                return (within.Count == 0 || within.Exists(candidate => IsInNamespace(@namespace, candidate)))
                    && (exactly.Count == 0 || exactly.Exists(candidate => string.Equals(@namespace, candidate, StringComparison.Ordinal)))
                    && !outside.Exists(candidate => IsInNamespace(@namespace, candidate));
            };
        }

        Regex? included = WildcardRegex(rule.NamedString(AttributeMembers.TypeNameFilter));
        Regex? excluded = WildcardRegex(rule.NamedString(AttributeMembers.NotTypeNameFilter));
        if (included is not null || excluded is not null)
        {
            yield return type =>
            {
                string name = type.NameWithoutTypeArguments();

                return (included is null || included.IsMatch(name)) && (excluded is null || !excluded.IsMatch(name));
            };
        }
    }

    private static List<string> Namespaces(ScanRule rule, string namesProperty, string typesProperty) =>
        [.. rule.NamedStrings(namesProperty), .. rule.NamedTypes(typesProperty).Select(type => type.NamespaceName())];

    private static bool IsInNamespace(string @namespace, string candidate) =>
        string.Equals(@namespace, candidate, StringComparison.Ordinal)
        || @namespace.StartsWith(candidate + ".", StringComparison.Ordinal);
}
