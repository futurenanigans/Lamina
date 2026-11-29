using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lamina.Generator.Incremental;

/// <summary>What one generator run reads: a compilation and the methods in it that may be registration methods.</summary>
/// <remarks>Two inputs are equal when nothing a registration method reads differs between them, so Roslyn keeps the
/// generated code of the earlier one while only member bodies are edited. Roslyn keeps the earlier compilation alive
/// with it until a declaration changes.</remarks>
internal sealed class GenerationInput(Compilation compilation, ImmutableArray<MethodDeclarationSyntax> candidates) : IEquatable<GenerationInput>
{
    private ImmutableHashSet<SyntaxTree> _reportedIn = [];

    public Compilation Compilation { get; } = compilation;

    public ImmutableArray<MethodDeclarationSyntax> Candidates { get; } = candidates;

    public void Report(SourceProductionContext production, Diagnostic diagnostic)
    {
        if (diagnostic.Location.SourceTree is { } tree)
        {
            ImmutableInterlocked.Update(ref _reportedIn, static (trees, reportedIn) => trees.Add(reportedIn), tree);
        }

        production.ReportDiagnostic(diagnostic);
    }

    // A diagnostic's position is a span of one syntax tree, which an edit above it in the same file moves, so a
    // tree a diagnostic was reported in equals only itself.
    // test: {"project":"../../tests/Lamina.Generator.Tests/Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.EditReuseTests.BodyEditAboveAReportedAttributeMovesItsDiagnosticWithIt"}
    public bool Equals(GenerationInput? other) =>
        other is not null
        && DeclarationSurface.IsUnchanged(
            Compilation,
            other.Compilation,
            tree => _reportedIn.Contains(tree) || other._reportedIn.Contains(tree));

    public override bool Equals(object? obj) => Equals(obj as GenerationInput);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Compilation.AssemblyName ?? string.Empty);
}
