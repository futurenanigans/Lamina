using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using Lamina.Generator.Aot;
using Lamina.Generator.Decorators;
using Lamina.Generator.Incremental;
using Lamina.Generator.Rules;
using Lamina.Generator.Scanning;
using Lamina.Generator.Symbols;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Lamina.Generator;

/// <summary>Implements partial methods marked with Lamina attributes as straight-line registration code.</summary>
/// <remarks>Scanning reads every type in the scanned assemblies, so the output depends on the whole compilation. It
/// is recomputed when a <see cref="GenerationInput"/> differs from the one before it, which an edit inside a member
/// body rarely causes.</remarks>
[Generator(LanguageNames.CSharp)]
public sealed class LaminaGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        IncrementalValuesProvider<MethodDeclarationSyntax> methods = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is MethodDeclarationSyntax { AttributeLists.Count: > 0 },
            static (syntax, _) => (MethodDeclarationSyntax)syntax.Node);

        context.RegisterSourceOutput(
            methods.Collect().Combine(context.CompilationProvider).Select(static (source, _) => new GenerationInput(source.Right, source.Left)),
            Execute);
    }

    private static void Execute(SourceProductionContext production, GenerationInput input)
    {
        Compilation compilation = input.Compilation;
        if (input.Candidates.IsDefaultOrEmpty || LaminaAttributes.Find(compilation) is not { } attributes)
        {
            return;
        }

        CancellationToken cancellationToken = production.CancellationToken;
        List<CandidateMethod> candidates = CandidateMethod.Find(input, attributes, cancellationToken);
        if (ServiceCollectionType.Find(compilation) is not { } serviceCollection)
        {
            string whyMissing = ServiceCollectionType.WhyMissing(compilation);
            foreach (CandidateMethod candidate in candidates)
            {
                input.Report(production, candidate.ServiceCollectionUnresolved(whyMissing));
            }

            return;
        }

        var catalog = new TypeCatalog(cancellationToken);
        var namedDecorators = new NamedDecorators(candidates.SelectMany(candidate => candidate.Rules).OfType<DecorateRule>());
        var generator = new MethodGenerator(
            new MethodScans(compilation, catalog, serviceCollection, namedDecorators, cancellationToken),
            new MethodDecorations(compilation, catalog, cancellationToken),
            new ValueTypeClosures(compilation, cancellationToken));
        var hintNames = new HintNames();

        foreach (CandidateMethod candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!RegistrationMethod.TryCreate(candidate, serviceCollection, out RegistrationMethod? method, out Diagnostic? invalid))
            {
                input.Report(production, invalid);
                continue;
            }

            string source = generator.Generate(method, candidate.Diagnostics);
            foreach (Diagnostic diagnostic in candidate.Diagnostics)
            {
                input.Report(production, diagnostic);
            }

            production.AddSource(hintNames.For(candidate.Symbol), SourceText.From(source, Encoding.UTF8));
        }
    }
}
