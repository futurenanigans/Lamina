using System.Linq;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Scanning;

/// <summary>The types generated code cannot name because they are marked <c>[Obsolete]</c> as an error.</summary>
internal sealed class ObsoleteAsError(Compilation compilation)
{
    private readonly INamedTypeSymbol? _obsolete = compilation.GetTypeByMetadataName("System.ObsoleteAttribute");

    // Naming a type is an error when it or any type containing it is obsolete as an error, and no pragma suppresses it.
    // test: {"project":"../../tests/Lamina.Generator.Tests/Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.EmissionTests.ClassObsoleteAsAnErrorAndWhatItContainsAreLeftOutOfAScan"}
    public bool Contains(INamedTypeSymbol type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            if (current.GetAttributes().Any(attribute => attribute.Is(_obsolete) && attribute.ConstructorArguments is [_, { Value: true }]))
            {
                return true;
            }
        }

        return false;
    }
}
