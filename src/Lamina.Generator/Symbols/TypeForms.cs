using System.Linq;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Symbols;

/// <summary>The generic form of a type, and whether generated code can name it.</summary>
internal static class TypeForms
{
    public static bool IsOpenGenericDefinition(this INamedTypeSymbol type) =>
        type.IsGenericType && SymbolEqualityComparer.Default.Equals(type, type.OriginalDefinition);

    public static INamedTypeSymbol Normalize(this INamedTypeSymbol type) =>
        type.IsUnboundGenericType ? type.OriginalDefinition : type;

    public static bool ContainsTypeParameters(this ITypeSymbol type) =>
        type switch
        {
            ITypeParameterSymbol => true,
            IArrayTypeSymbol array => array.ElementType.ContainsTypeParameters(),
            INamedTypeSymbol named => named.TypeArguments.Any(ContainsTypeParameters),
            _ => false,
        };

    public static bool IsEffectivelyPublic(this INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility != Accessibility.Public)
            {
                return false;
            }
        }

        return true;
    }

    public static bool IsNameableWithin(this ITypeSymbol type, Compilation compilation, INamedTypeSymbol within) =>
        type switch
        {
            IArrayTypeSymbol array => array.ElementType.IsNameableWithin(compilation, within),
            INamedTypeSymbol named => !named.IsDeclaredInFileLocalType()
                && compilation.IsSymbolAccessibleWithin(named.OriginalDefinition, within)
                && named.TypeArguments.All(argument => argument is ITypeParameterSymbol || argument.IsNameableWithin(compilation, within)),
            ITypeParameterSymbol => true,
            _ => false,
        };

    // Generated code is never in the file that declares a file-local type, so it can name neither that type nor a type
    // nested in it, whatever accessibility the nested type declares.
    // test: {"project":"../../tests/Lamina.Generator.Tests/Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.EmissionTests.FileLocalClassAndWhatOnlyItCanNameAreLeftOutOfGeneratedCode"}
    private static bool IsDeclaredInFileLocalType(this INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.IsFileLocal)
            {
                return true;
            }
        }

        return false;
    }
}
