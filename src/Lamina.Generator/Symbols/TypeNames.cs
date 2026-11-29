using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Symbols;

/// <summary>How a type is spelled in generated code and in diagnostics.</summary>
internal static class TypeNames
{
    private static readonly SymbolDisplayFormat s_nullableFullyQualified =
        SymbolDisplayFormat.FullyQualifiedFormat.AddMiscellaneousOptions(
            SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    private static readonly SymbolDisplayFormat s_nameWithoutTypeArguments = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces,
        genericsOptions: SymbolDisplayGenericsOptions.None);

    private static readonly SymbolDisplayFormat s_nameWithContainingTypes = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes);

    public static string FullName(this ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    public static string FullNameWithNullability(this ITypeSymbol type) => type.ToDisplayString(s_nullableFullyQualified);

    public static string NameWithoutTypeArguments(this INamedTypeSymbol type) => type.ToDisplayString(s_nameWithoutTypeArguments);

    public static string Short(this ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);

    public static string ShortWithContainingTypes(this ITypeSymbol type) => type.ToDisplayString(s_nameWithContainingTypes);

    public static string TypeOfOperand(this INamedTypeSymbol type) =>
        type.IsOpenGenericDefinition() ? type.ConstructUnboundGenericType().FullName() : type.FullName();

    public static string NamespaceName(this INamedTypeSymbol type) =>
        type.ContainingNamespace is null || type.ContainingNamespace.IsGlobalNamespace
            ? string.Empty
            : type.ContainingNamespace.ToDisplayString();
}
