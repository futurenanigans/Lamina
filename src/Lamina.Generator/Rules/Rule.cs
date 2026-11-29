using System.Collections.Generic;
using System.Linq;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Rules;

/// <summary>One rule read from a Lamina attribute, with the type that held it as its origin.</summary>
internal abstract class Rule(AttributeData attribute, Location location, string origin)
{
    public AttributeData Attribute { get; } = attribute;

    public Location Location { get; } = location;

    public string Origin { get; } = origin;

    public TypedConstant Named(string name) =>
        Attribute.NamedArguments.FirstOrDefault(argument => argument.Key == name).Value;

    public INamedTypeSymbol? NamedType(string name) => (Named(name).Value as INamedTypeSymbol)?.Normalize();

    public IReadOnlyList<INamedTypeSymbol> NamedTypes(string name) =>
        Named(name) is { Kind: TypedConstantKind.Array, IsNull: false } array
            ? [.. array.Values.Select(value => value.Value).OfType<INamedTypeSymbol>().Select(type => type.Normalize())]
            : [];

    public IReadOnlyList<string> NamedStrings(string name) =>
        Named(name) is { Kind: TypedConstantKind.Array, IsNull: false } array
            ? [.. array.Values.Select(value => value.Value).OfType<string>()]
            : [];

    public string? NamedString(string name) => Named(name).Value as string;

    public bool NamedBool(string name) => Named(name).Value is true;

    public int NamedInt(string name, int fallback) => Named(name).Value is int value ? value : fallback;
}

/// <remarks><c>Included</c> marks a scan read from an <c>[Include]</c>d profile, which may find nothing in an
/// application without the classes it is written for. <c>Holder</c> is the type that declared the scan, where its
/// <c>Handler</c> is looked up.</remarks>
internal sealed class ScanRule(AttributeData attribute, Location location, string origin, bool included, INamedTypeSymbol holder)
    : Rule(attribute, location, origin)
{
    public bool Included { get; } = included;

    public INamedTypeSymbol Holder { get; } = holder;
}

/// <summary>One decorator applied to one service, as an attribute names it.</summary>
/// <remarks>The label is how generated code names the attribute, such as <c>TryDecorate</c> or
/// <c>DecorateChain, innermost of 3</c>. The occurrence numbers each attribute as it is read, so a profile included
/// twice counts as two attributes and the links of one chain as one.</remarks>
internal sealed record Decoration(INamedTypeSymbol? ServiceType, INamedTypeSymbol? DecoratorType, bool Required, string Label, int Occurrence);

internal sealed class DecorateRule(AttributeData attribute, Location location, string origin, Decoration decoration)
    : Rule(attribute, location, origin)
{
    public INamedTypeSymbol? ServiceType => decoration.ServiceType;

    public INamedTypeSymbol? DecoratorType => decoration.DecoratorType;

    public bool Required => decoration.Required;

    public string Label => decoration.Label;

    public int Occurrence => decoration.Occurrence;
}
