using System.Collections.Generic;
using Lamina.Generator.Emission;
using Lamina.Generator.Reporting;
using Microsoft.CodeAnalysis;

namespace Lamina.Generator.Rules;

internal static class KeyExpressions
{
    public static string? From(TypedConstant key, string name, Location location, List<Diagnostic> diagnostics)
    {
        if (key.Kind == TypedConstantKind.Error || key.IsNull)
        {
            return null;
        }

        string? expression = key.ToCSharpExpression();
        if (expression is null)
        {
            diagnostics.Add(Diagnostic.Create(Diagnostics.UnsupportedAttributeValue, location, name));
        }

        return expression;
    }
}
