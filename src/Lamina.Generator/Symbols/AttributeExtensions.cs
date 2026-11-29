using System;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Symbols;

/// <summary>Which attribute class an attribute is, which types carry it, and where it was written.</summary>
internal static class AttributeExtensions
{
    public static bool Is(this AttributeData attribute, INamedTypeSymbol? attributeType) =>
        attributeType is not null && SymbolEqualityComparer.Default.Equals(attribute.AttributeClass?.OriginalDefinition, attributeType);

    public static bool HasAttribute(this INamedTypeSymbol type, INamedTypeSymbol attributeType)
    {
        INamedTypeSymbol definition = attributeType.OriginalDefinition;

        return type.Declares(definition)
            || (definition.IsInheritedByDerivedClasses() && type.BaseTypes().Any(baseType => baseType.Declares(definition)));
    }

    public static Location LocationWithin(this AttributeData attribute, Compilation compilation, Location fallback, CancellationToken cancellationToken) =>
        attribute.ApplicationSyntaxReference is { } reference && compilation.ContainsSyntaxTree(reference.SyntaxTree)
            ? reference.GetSyntax(cancellationToken).GetLocation()
            : fallback;

    private static bool Declares(this INamedTypeSymbol type, INamedTypeSymbol attributeDefinition)
    {
        return type.GetAttributes().Any(attribute => attribute.Is(attributeDefinition));
    }

    // The usage in effect for an attribute class is the nearest one declared on it or on a base attribute class, and
    // System.Attribute ends every chain with an inherited usage.
    // test: {"project":"../../tests/Lamina.Tests/Lamina.Tests.csproj","framework":"net10.0","member":"M:Lamina.Tests.Scanning.ScanTests.AttributeTakingNotInheritedFromItsBaseAttributeDoesNotApplyToADerivedClass"}
    private static bool IsInheritedByDerivedClasses(this INamedTypeSymbol attributeDefinition)
    {
        AttributeData? usage = new[] { attributeDefinition }
            .Concat(attributeDefinition.BaseTypes())
            .SelectMany(attributeClass => attributeClass.GetAttributes())
            .FirstOrDefault(IsAttributeUsage);

        return usage?.NamedArguments.FirstOrDefault(argument => argument.Key == nameof(AttributeUsageAttribute.Inherited)).Value.Value is not false;
    }

    private static bool IsAttributeUsage(AttributeData attribute)
    {
        return attribute.AttributeClass is
        {
            Name: nameof(AttributeUsageAttribute),
            ContainingType: null,
            ContainingNamespace: { Name: nameof(System), ContainingNamespace.IsGlobalNamespace: true },
        };
    }
}
