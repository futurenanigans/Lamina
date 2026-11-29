using System;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Symbols;

/// <summary>Finds <c>IServiceCollection</c>, the parameter every registration method takes.</summary>
internal static class ServiceCollectionType
{
    private const string MetadataName = "Microsoft.Extensions.DependencyInjection.IServiceCollection";

    public static INamedTypeSymbol? Find(Compilation compilation) => compilation.GetTypeByMetadataName(MetadataName);

    public static string WhyMissing(Compilation compilation)
    {
        string[] definers =
        [
            .. compilation.GetTypesByMetadataName(MetadataName)
                .Select(type => type.ContainingAssembly.Name)
                .OrderBy(name => name, StringComparer.Ordinal),
        ];

        // Stryker disable String : diagnostic message text
        return definers.Length == 0
            ? "is not defined in any referenced assembly"
            : $"is defined in more than one referenced assembly ({string.Join(", ", definers)})";
        // Stryker restore String
    }
}
