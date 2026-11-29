using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lamina.Generator.Benchmarks;

public enum Edit
{
    UnrelatedBody,
    RegistrationFileBody,
    NewScannedClass,
}

/// <summary>One generator driver kept across edits of one project, as an editor keeps it: each edit yields a
/// compilation no code has asked a symbol of, and running the driver on it replaces the driver's cached state.</summary>
/// <remarks>A body edit alternates between the two versions of its file. Adding the scanned class first removes it
/// again and runs the driver on that compilation, so the run that follows always sees the class appear. A prepared
/// compilation can be taken once, so a job that invokes a benchmark twice per iteration fails where it would have
/// measured a run against the driver's own last input.</remarks>
internal sealed class EditorSession
{
    private readonly SyntheticProject _project;
    private readonly Edit _edit;
    private GeneratorDriver _driver;
    private CSharpCompilation _current;
    private CSharpCompilation? _prepared;
    private int _shown;

    private EditorSession(SyntheticProject project, Edit edit, GeneratorDriver driver, CSharpCompilation current)
    {
        _project = project;
        _edit = edit;
        _driver = driver;
        _current = current;
    }

    public CSharpCompilation Current => _current;

    public static EditorSession Open(SyntheticProject project, Edit edit, bool trackSteps = false)
    {
        CSharpCompilation compilation = project.NewCompilation();
        GeneratorDriver driver = NewDriver(trackSteps).RunGenerators(compilation);
        GeneratorDriverRunResult result = driver.GetRunResult();
        if (result.GeneratedTrees.Length != project.Methods || !result.Diagnostics.IsEmpty)
        {
            throw new InvalidOperationException(
                $"Expected {project.Methods} generated files and no diagnostics, got {result.GeneratedTrees.Length} files. "
                + string.Join(Environment.NewLine, result.Diagnostics));
        }

        return new EditorSession(project, edit, driver, compilation);
    }

    public static GeneratorDriver NewDriver(bool trackSteps = false) =>
        CSharpGeneratorDriver.Create(
            [new LaminaGenerator().AsSourceGenerator()],
            parseOptions: SyntheticProject.ParseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackSteps));

    public void PrepareEdit()
    {
        if (_edit == Edit.NewScannedClass)
        {
            if (_current.ContainsSyntaxTree(_project.AddedHandler))
            {
                _current = _current.RemoveSyntaxTrees(_project.AddedHandler);
                _driver = _driver.RunGenerators(_current);
            }

            _prepared = _current.AddSyntaxTrees(_project.AddedHandler);
            return;
        }

        ImmutableArray<SyntaxTree> versions = _edit == Edit.UnrelatedBody ? _project.UnrelatedFile : _project.RegistrationFile;
        SyntaxTree shown = versions[_shown];
        _shown = 1 - _shown;
        _prepared = _current.ReplaceSyntaxTree(shown, versions[_shown]);
    }

    public CSharpCompilation TakePrepared()
    {
        _current = _prepared ?? throw new InvalidOperationException("No edit is prepared: the job must invoke the benchmark once per iteration.");
        _prepared = null;

        return _current;
    }

    public GeneratorDriver RunPrepared()
    {
        _driver = _driver.RunGenerators(TakePrepared());

        return _driver;
    }

    public GeneratorDriver RunUnchanged()
    {
        _driver = _driver.RunGenerators(_current);

        return _driver;
    }

    public GeneratorDriverRunResult LastRun() => _driver.GetRunResult();

    public ImmutableArray<Diagnostic> ErrorsWithGeneratedCode()
    {
        _driver.RunGeneratorsAndUpdateCompilation(_current, out Compilation updated, out _);

        return [.. updated.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)];
    }
}
