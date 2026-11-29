using BenchmarkDotNet.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lamina.Generator.Benchmarks;

/// <summary>One generator run after an edit, on a driver that has already run on the project, with one registration
/// method. The edit is to an unrelated method body, which the generator answers from its last run, or adds a class
/// that a scan selects, which it generates again for.</summary>
[MemoryDiagnoser]
public class EditorLoop
{
    private EditorSession? _session;

    [Params(100, 1000, 5000)]
    public int Classes { get; set; }

    [Params(Shape.Scan, Shape.Combined)]
    public Shape Shape { get; set; }

    [Params(Edit.UnrelatedBody, Edit.NewScannedClass)]
    public Edit Edit { get; set; }

    [GlobalSetup]
    public void OpenProject() => _session = EditorSession.Open(SyntheticProject.Create(Classes, methods: 1, Shape), Edit);

    [IterationSetup]
    public void PrepareEdit() => _session!.PrepareEdit();

    [Benchmark]
    public GeneratorDriver RunGenerators() => _session!.RunPrepared();
}

/// <summary>The same run as <see cref="EditorLoop"/> at one project size, over each kind of edit and one or ten
/// registration methods.</summary>
[MemoryDiagnoser]
public class EditKinds
{
    private EditorSession? _session;

    [Params(1000)]
    public int Classes { get; set; }

    [Params(1, 10)]
    public int Methods { get; set; }

    [Params(Edit.UnrelatedBody, Edit.RegistrationFileBody, Edit.NewScannedClass)]
    public Edit Edit { get; set; }

    [GlobalSetup]
    public void OpenProject() => _session = EditorSession.Open(SyntheticProject.Create(Classes, Methods, Shape.Combined), Edit);

    [IterationSetup]
    public void PrepareEdit() => _session!.PrepareEdit();

    [Benchmark]
    public GeneratorDriver RunGenerators() => _session!.RunPrepared();
}

/// <summary>The same run as <see cref="EditorLoop"/> for an edit to an unrelated method body with one registration
/// method, over shapes that add one rule at a time.</summary>
[MemoryDiagnoser]
public class RuleCost
{
    private EditorSession? _session;

    [Params(5000)]
    public int Classes { get; set; }

    [Params(Shape.Scan, Shape.ScanAndDecorate, Shape.ScanAndLibrary, Shape.Combined, Shape.CombinedAndOpenGeneric)]
    public Shape Shape { get; set; }

    [GlobalSetup]
    public void OpenProject() => _session = EditorSession.Open(SyntheticProject.Create(Classes, methods: 1, Shape), Edit.UnrelatedBody);

    [IterationSetup]
    public void PrepareEdit() => _session!.PrepareEdit();

    [Benchmark]
    public GeneratorDriver RunGenerators() => _session!.RunPrepared();
}

/// <summary>The first run of a new driver on a new compilation of already parsed trees, in a process that has run the
/// generator before.</summary>
[MemoryDiagnoser]
public class FirstRun
{
    private SyntheticProject? _project;
    private CSharpCompilation? _compilation;
    private GeneratorDriver? _driver;

    [Params(100, 1000, 5000)]
    public int Classes { get; set; }

    [GlobalSetup]
    public void ParseProject()
    {
        _project = SyntheticProject.Create(Classes, methods: 1, Shape.Combined);
        EditorSession.Open(_project, Edit.UnrelatedBody);
    }

    [IterationSetup]
    public void LoadProject()
    {
        _compilation = _project!.NewCompilation();
        _driver = EditorSession.NewDriver();
    }

    [Benchmark]
    public GeneratorDriver RunGenerators()
    {
        CSharpCompilation compilation = _compilation ?? throw new InvalidOperationException("The job must invoke the benchmark once per iteration.");
        _compilation = null;

        return _driver!.RunGenerators(compilation);
    }
}

/// <summary>What the compiler charges for reading the types of the application's own assembly after an edit to an
/// unrelated method body, with no generator involved, and what a driver run costs when nothing changed.</summary>
[MemoryDiagnoser]
public class SymbolFloor
{
    private EditorSession? _edited;
    private EditorSession? _idle;
    private CSharpCompilation? _compilation;

    [Params(1000, 5000)]
    public int Classes { get; set; }

    [GlobalSetup]
    public void OpenProject()
    {
        SyntheticProject project = SyntheticProject.Create(Classes, methods: 1, Shape.Scan);
        _edited = EditorSession.Open(project, Edit.UnrelatedBody);
        _idle = EditorSession.Open(project, Edit.UnrelatedBody);
    }

    [IterationSetup]
    public void PrepareEdit()
    {
        _edited!.PrepareEdit();
        _compilation = _edited.TakePrepared();
    }

    [Benchmark]
    public int EnumerateTypes() => SymbolWalks.ThroughTypeMembers(TakeGlobalNamespace()).Count();

    [Benchmark]
    public int EnumerateTypesThroughGetMembers() => SymbolWalks.ThroughMembers(TakeGlobalNamespace()).Count();

    [Benchmark]
    public int EnumerateAndSortByDisplayString() => SymbolWalks.SortedByDisplayString(TakeGlobalNamespace()).Count;

    [Benchmark]
    public int EnumerateTypesWithAllInterfaces() => SymbolWalks.ThroughTypeMembers(TakeGlobalNamespace()).Sum(type => type.AllInterfaces.Length);

    [Benchmark]
    public int ReadWhatAHandlerScanReads() => SymbolWalks.InterfacesAndConstructorsOfImplementers(TakeGlobalNamespace(), "IHandler");

    [Benchmark]
    public GeneratorDriver RunGeneratorsUnchanged() => _idle!.RunUnchanged();

    private INamespaceSymbol TakeGlobalNamespace()
    {
        CSharpCompilation compilation = _compilation ?? throw new InvalidOperationException("The job must invoke the benchmark once per iteration.");
        _compilation = null;

        return compilation.Assembly.GlobalNamespace;
    }
}
