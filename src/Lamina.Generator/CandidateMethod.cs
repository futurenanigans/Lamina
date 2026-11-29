using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using Lamina.Generator.Incremental;
using Lamina.Generator.Rules;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lamina.Generator;

/// <summary>A method that carries Lamina attributes, with the rules read from them and what reading them
/// reported.</summary>
internal sealed record CandidateMethod(
    MethodDeclarationSyntax Syntax,
    IMethodSymbol Symbol,
    ImmutableArray<Rule> Rules,
    List<Diagnostic> Diagnostics)
{
    public Diagnostic ServiceCollectionUnresolved(string whyMissing) =>
        Diagnostic.Create(Reporting.Diagnostics.ServiceCollectionUnresolved, Syntax.Identifier.GetLocation(), Symbol.Name, whyMissing);

    public static List<CandidateMethod> Find(GenerationInput input, LaminaAttributes attributes, CancellationToken cancellationToken)
    {
        Compilation compilation = input.Compilation;
        var methods = new List<CandidateMethod>();
        foreach (MethodDeclarationSyntax syntax in input.Candidates
            .OrderBy(syntax => syntax.SyntaxTree.FilePath, StringComparer.Ordinal)
            .ThenBy(syntax => syntax.SpanStart))
        {
            cancellationToken.ThrowIfCancellationRequested();

            SemanticModel model = compilation.GetSemanticModel(syntax.SyntaxTree);
            // The implementation part of a partial method shares the definition's attributes; the definition reports.
            // test: {"project":"../../tests/Lamina.Generator.Tests/Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.DiagnosticTests.EachInvalidMethodNamesTheConditionItBreaks"}
            if (model.GetDeclaredSymbol(syntax, cancellationToken) is IMethodSymbol { PartialDefinitionPart: null } symbol
                && symbol.GetAttributes().Any(attribute => attributes.KindOf(attribute) != RuleAttribute.None))
            {
                var diagnostics = new List<Diagnostic>();
                methods.Add(new CandidateMethod(syntax, symbol, RuleReader.Read(symbol, compilation, attributes, diagnostics, cancellationToken), diagnostics));
            }
        }

        return methods;
    }
}
