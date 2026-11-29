using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator;

/// <summary>Names each generated file after its method, suffixed when two methods would share a name.</summary>
internal sealed class HintNames
{
    private readonly HashSet<string> _used = new(StringComparer.OrdinalIgnoreCase);

    public string For(IMethodSymbol symbol)
    {
        char[] characters = $"{symbol.ContainingType.ToDisplayString()}.{symbol.Name}".ToCharArray();
        for (int i = 0; i < characters.Length; i++)
        {
            if (!char.IsLetterOrDigit(characters[i]) && characters[i] != '.')
            {
                characters[i] = '_';
            }
        }

        string baseName = new(characters);

        string name = baseName + ".g.cs";
        for (int suffix = 2; !_used.Add(name); suffix++)
        {
            name = $"{baseName}_{suffix}.g.cs";
        }

        return name;
    }
}
