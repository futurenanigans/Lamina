using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lamina.Generator.Tests;

/// <summary>One generator driver kept across edits of one project and of the library it references, as an editor keeps
/// it, beside what a new driver produces for the same compilation.</summary>
internal sealed class EditSession
{
    private static readonly CSharpParseOptions s_parseOptions = new(LanguageVersion.Latest);

    private GeneratorDriver _driver;
    private CSharpCompilation _current;
    private CSharpCompilation? _library;

    private EditSession(CSharpCompilation current, CSharpCompilation? library)
    {
        _current = current;
        _library = library;
        _driver = NewDriver().RunGenerators(current);
    }

    public bool LastRunReusedItsOutput =>
        _driver.GetRunResult().Results.Single().TrackedOutputSteps
            .SelectMany(step => step.Value)
            .SelectMany(run => run.Outputs)
            .All(output => output.Reason == IncrementalStepRunReason.Cached);

    public static CSharpParseOptions ParseOptions => s_parseOptions;

    /// <summary>A session on a compilation built elsewhere, such as by a workspace.</summary>
    public static EditSession On(CSharpCompilation compilation) => new(compilation, library: null);

    public static EditSession Open(params string[] sources) => new(GeneratorHarness.Compile("App", sources), library: null);

    public static EditSession OpenWithLibrary(string librarySource, params string[] sources)
    {
        CSharpCompilation library = GeneratorHarness.Compile("Library", [librarySource]);

        return new EditSession(GeneratorHarness.Compile("App", sources).AddReferences(library.ToMetadataReference()), library);
    }

    /// <summary>Replaces <paramref name="old"/> with <paramref name="replacement"/> in the source at
    /// <paramref name="sourceIndex"/> and runs the kept driver on the result.</summary>
    public void Edit(int sourceIndex, string old, string replacement) =>
        Change(compilation => Replace(compilation, sourceIndex, old, replacement));

    /// <summary>Replaces whichever of the two texts the source at <paramref name="sourceIndex"/> holds with the other,
    /// <paramref name="other"/> first when it holds both.</summary>
    public void Toggle(int sourceIndex, string one, string other)
    {
        if (_current.SyntaxTrees[sourceIndex].ToString().Contains(other, StringComparison.Ordinal))
        {
            Edit(sourceIndex, other, one);
        }
        else
        {
            Edit(sourceIndex, one, other);
        }
    }

    public void ToggleLibrary(string one, string other)
    {
        if (_library?.SyntaxTrees[0].ToString().Contains(other, StringComparison.Ordinal) == true)
        {
            EditLibrary(other, one);
        }
        else
        {
            EditLibrary(one, other);
        }
    }

    /// <summary>Runs the kept driver on what <paramref name="change"/> makes of the current compilation.</summary>
    public void Change(Func<CSharpCompilation, CSharpCompilation> change)
    {
        _current = change(_current);
        _driver = _driver.RunGenerators(_current);
    }

    public static SyntaxTree Parse(string source, string path) => CSharpSyntaxTree.ParseText(source, s_parseOptions, path);

    public void EditLibrary(string old, string replacement)
    {
        CSharpCompilation library = _library ?? throw new InvalidOperationException("The session has no library.");
        MetadataReference reference = _current.References.OfType<CompilationReference>().Single();

        _library = Replace(library, 0, old, replacement);
        Change(compilation => compilation.ReplaceReference(reference, _library.ToMetadataReference()));
    }

    /// <summary>The generated files and the diagnostics with their positions, from the kept driver's last run.</summary>
    public string Kept() => Describe(_driver.GetRunResult());

    /// <summary>The same from a new driver on the current compilation.</summary>
    public string Fresh() => Describe(NewDriver().RunGenerators(_current).GetRunResult());

    private static CSharpCompilation Replace(CSharpCompilation compilation, int sourceIndex, string old, string replacement)
    {
        SyntaxTree tree = compilation.SyntaxTrees[sourceIndex];
        string text = tree.ToString();
        if (!text.Contains(old, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"'{old}' is not in {tree.FilePath}.");
        }

        return compilation.ReplaceSyntaxTree(tree, Parse(text.Replace(old, replacement, StringComparison.Ordinal), tree.FilePath));
    }

    private static CSharpGeneratorDriver NewDriver() =>
        CSharpGeneratorDriver.Create(
            [new LaminaGenerator().AsSourceGenerator()],
            parseOptions: s_parseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    private static string Describe(GeneratorDriverRunResult run) =>
        string.Join(
            Environment.NewLine,
            run.Results
                .SelectMany(result => result.GeneratedSources)
                .Select(generated => $"{generated.HintName}{Environment.NewLine}{generated.SourceText}")
                .Concat(run.Diagnostics.Select(diagnostic => diagnostic.ToString())));
}
