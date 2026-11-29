using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Generator.Tests;

internal static class GeneratorHarness
{
    private static readonly CSharpCompilationOptions s_options =
        new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);

    private static readonly ImmutableArray<MetadataReference> s_references =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path)),
        MetadataReference.CreateFromFile(typeof(ScanAttribute).Assembly.Location),
        MetadataReference.CreateFromFile(typeof(IServiceCollection).Assembly.Location),
    ];

    public static CSharpCompilationOptions Options => s_options;

    public static ImmutableArray<MetadataReference> References => s_references;

    public static ImmutableArray<Diagnostic> Run(string source, string? librarySource = null, bool libraryAsCompilation = false)
    {
        ImmutableArray<MetadataReference> references = librarySource is null
            ? s_references
            : s_references.Add(libraryAsCompilation ? CompileLibrary(librarySource).ToMetadataReference() : EmitLibrary(librarySource));

        CSharpCompilation compilation = Compile("App", [source], references);
        CSharpGeneratorDriver.Create(new LaminaGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out ImmutableArray<Diagnostic> diagnostics);

        return diagnostics.AddRange(output.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error));
    }

    /// <summary>The generated files, by hint name, for a compilation of <paramref name="sources"/> in the order given.</summary>
    public static ImmutableArray<(string HintName, string Text)> Generate(params string[] sources) =>
        [
            .. RunOn(Compile("App", sources, s_references)).Results
                .SelectMany(result => result.GeneratedSources)
                .Select(generated => (generated.HintName, generated.SourceText.ToString())),
        ];

    /// <summary>Warnings and errors the compiler reports inside generated files, with every warning level enabled.</summary>
    public static ImmutableArray<Diagnostic> GeneratedCodeDiagnostics(string source)
    {
        CSharpCompilation compilation = Compile("App", [source], s_references)
            .WithOptions(s_options.WithWarningLevel(9999).WithGeneralDiagnosticOption(ReportDiagnostic.Default));
        CSharpGeneratorDriver.Create(new LaminaGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out Compilation output, out _);
        if (output.SyntaxTrees.Count() == compilation.SyntaxTrees.Length)
        {
            throw new InvalidOperationException("The generator produced no file to check.");
        }

        return
        [
            .. output.GetDiagnostics().Where(diagnostic =>
                diagnostic.Severity >= DiagnosticSeverity.Warning
                && diagnostic.Location.SourceTree is { } tree
                && !compilation.SyntaxTrees.Contains(tree)),
        ];
    }

    public static void RunCancellingOnFirstBindingIn(int sourceIndex, params string[] sources)
    {
        using var cancellation = new CancellationTokenSource();
        CSharpCompilation compilation = Compile("App", sources, s_references);
        var provider = new CancelOnFirstBindingIn(compilation.SyntaxTrees[sourceIndex], cancellation);

        CSharpGeneratorDriver.Create(new LaminaGenerator())
            .RunGenerators(compilation.WithOptions(s_options.WithSyntaxTreeOptionsProvider(provider)), cancellation.Token);
    }

    private static GeneratorDriverRunResult RunOn(CSharpCompilation compilation) =>
        CSharpGeneratorDriver.Create(new LaminaGenerator()).RunGenerators(compilation).GetRunResult();

    private static CSharpCompilation CompileLibrary(string source) => Compile("Library", [source], s_references);

    private static PortableExecutableReference EmitLibrary(string source)
    {
        using var stream = new MemoryStream();
        EmitResult result = CompileLibrary(source).Emit(stream);
        if (!result.Success)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
        }

        return MetadataReference.CreateFromImage(stream.ToArray());
    }

    public static CSharpCompilation Compile(string name, IEnumerable<string> sources) => Compile(name, sources, s_references);

    private static CSharpCompilation Compile(string name, IEnumerable<string> sources, IEnumerable<MetadataReference> references) =>
        CSharpCompilation.Create(
            name,
            sources.Select((source, index) =>
                CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest), path: $"File{index}.cs")),
            references,
            s_options);

    // The compiler asks whether a tree is generated when it first binds a type name written in it, which the generator
    // causes only from inside a registration method for a tree that holds no registration method.
    // test: {"project":"Lamina.Generator.Tests.csproj","framework":"net10.0","member":"M:Lamina.Generator.Tests.CancellationTests.RunCancelledInsideARegistrationMethodStopsWithoutGeneratingIt(System.Int32)"}
    private sealed class CancelOnFirstBindingIn(SyntaxTree tree, CancellationTokenSource cancellation) : SyntaxTreeOptionsProvider
    {
        public override GeneratedKind IsGenerated(SyntaxTree bound, CancellationToken cancellationToken)
        {
            if (bound == tree)
            {
                cancellation.Cancel();
            }

            return GeneratedKind.Unknown;
        }

        public override bool TryGetDiagnosticValue(SyntaxTree bound, string diagnosticId, CancellationToken cancellationToken, out ReportDiagnostic severity)
        {
            severity = ReportDiagnostic.Default;
            return false;
        }

        public override bool TryGetGlobalDiagnosticValue(string diagnosticId, CancellationToken cancellationToken, out ReportDiagnostic severity)
        {
            severity = ReportDiagnostic.Default;
            return false;
        }
    }
}
