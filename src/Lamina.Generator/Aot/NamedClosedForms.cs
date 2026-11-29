using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lamina.Generator.Aot;

/// <summary>The closed forms of a generic type that the compilation's source names with a value-type argument, such as
/// <c>IRepository&lt;int&gt;</c> in a constructor parameter, a <c>typeof</c> or a <c>GetRequiredService</c> call.</summary>
/// <remarks>Each definition is looked up once per generator run; only generic names spelled like the definition are
/// bound.</remarks>
internal sealed class NamedClosedForms(Compilation compilation, CancellationToken cancellationToken)
{
    private readonly Dictionary<INamedTypeSymbol, IReadOnlyList<INamedTypeSymbol>> _found = new(SymbolEqualityComparer.Default);

    public IReadOnlyList<INamedTypeSymbol> WithValueTypeArguments(INamedTypeSymbol definition)
    {
        if (!_found.TryGetValue(definition, out IReadOnlyList<INamedTypeSymbol>? forms))
        {
            forms = Find(definition);
            _found[definition] = forms;
        }

        return forms;
    }

    private List<INamedTypeSymbol> Find(INamedTypeSymbol definition)
    {
        var forms = new List<INamedTypeSymbol>();
        foreach (SyntaxTree tree in compilation.SyntaxTrees)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SemanticModel? model = null;
            foreach (GenericNameSyntax name in tree.GetRoot(cancellationToken).DescendantNodes().OfType<GenericNameSyntax>())
            {
                if (name.Identifier.ValueText != definition.Name || name.Arity != definition.Arity)
                {
                    continue;
                }

                model ??= compilation.GetSemanticModel(tree);
                if (model.GetSymbolInfo(name, cancellationToken).Symbol is INamedTypeSymbol named
                    && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, definition)
                    && !named.ContainsTypeParameters()
                    && named.TypeArguments.Any(argument => argument.IsValueType))
                {
                    forms.Add(named);
                }
            }
        }

        return
        [
            .. forms
                .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default)
                .OrderBy(form => form.ToDisplayString(), StringComparer.Ordinal),
        ];
    }
}
