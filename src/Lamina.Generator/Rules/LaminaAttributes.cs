using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Rules;

internal enum RuleAttribute
{
    None,
    Scan,
    Decorate,
    TryDecorate,
    DecorateChain,
    TryDecorateChain,
    Include,
}

/// <summary>The attributes a registration method or a profile declares its rules with.</summary>
internal sealed class LaminaAttributes
{
    private readonly Dictionary<INamedTypeSymbol, RuleAttribute> _kinds = new(SymbolEqualityComparer.Default);

    private LaminaAttributes(Compilation compilation, INamedTypeSymbol scan)
    {
        _kinds[scan] = RuleAttribute.Scan;
        Add(compilation, "Lamina.DecorateAttribute", RuleAttribute.Decorate);
        Add(compilation, "Lamina.TryDecorateAttribute", RuleAttribute.TryDecorate);
        Add(compilation, "Lamina.DecorateChainAttribute", RuleAttribute.DecorateChain);
        Add(compilation, "Lamina.TryDecorateChainAttribute", RuleAttribute.TryDecorateChain);
        Add(compilation, "Lamina.IncludeAttribute", RuleAttribute.Include);
    }

    public static LaminaAttributes? Find(Compilation compilation) =>
        compilation.GetTypeByMetadataName("Lamina.ScanAttribute") is { } scan ? new LaminaAttributes(compilation, scan) : null;

    public RuleAttribute KindOf(AttributeData attribute) =>
        attribute.AttributeClass is { } attributeClass && _kinds.TryGetValue(attributeClass.OriginalDefinition, out RuleAttribute kind)
            ? kind
            : RuleAttribute.None;

    private void Add(Compilation compilation, string metadataName, RuleAttribute kind)
    {
        if (compilation.GetTypeByMetadataName(metadataName) is { } type)
        {
            _kinds[type] = kind;
        }
    }
}
