using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace Lamina.Generator.Tests;

/// <summary>Runs one kept driver on the compilations a Roslyn workspace builds for a project and the project it
/// references as their documents are edited, which is where an editor's compilations come from.</summary>
public class WorkspaceEditTests
{
    private const string Library = """
        namespace Platform;

        public interface IJob;

        public sealed class Nightly : IJob
        {
            public int Runs()
            {
                return 1;
            }
        }

        """;

    private const string Registrations = """
        using Microsoft.Extensions.DependencyInjection;
        using Lamina;

        namespace App;

        public static partial class Registrations
        {
            [Scan(FromAssemblyOf = typeof(Platform.IJob), AssignableTo = typeof(Platform.IJob))]
            [Scan(AssignableTo = typeof(Platform.IJob))]
            public static partial void Add(IServiceCollection services);
        }

        """;

    private const string Jobs = """
        namespace App;

        public sealed class Hourly : Platform.IJob
        {
            public int Runs()
            {
                return 1;
            }
        }

        """;

    private readonly ProjectId _library = ProjectId.CreateNewId();
    private readonly ProjectId _app = ProjectId.CreateNewId();

    [Theory]
    [InlineData("Jobs.cs")]
    [InlineData("Library.cs")]
    public async Task BodyEditOfAWorkspaceDocumentReusesTheGeneratedCode(string document)
    {
        using var workspace = new AdhocWorkspace();
        Solution solution = NewSolution(workspace);
        EditSession session = EditSession.On(await AppCompilationAsync(solution));
        string before = session.Kept();

        CSharpCompilation edited = await AppCompilationAsync(await EditAsync(solution, document, "return 1;", "return 2;"));
        session.Change(_ => edited);

        Assert.True(session.LastRunReusedItsOutput);
        Assert.Equal(before, session.Fresh());
    }

    [Theory]
    [InlineData("Jobs.cs", "public sealed class Hourly", "public sealed class Daily : Platform.IJob; public sealed class Hourly")]
    [InlineData("Library.cs", "public interface IJob;", "public interface IJob; public sealed class Weekly : IJob;")]
    public async Task NewClassInAWorkspaceDocumentIsGeneratedAgain(string document, string old, string replacement)
    {
        using var workspace = new AdhocWorkspace();
        Solution solution = NewSolution(workspace);
        EditSession session = EditSession.On(await AppCompilationAsync(solution));
        string before = session.Kept();

        CSharpCompilation edited = await AppCompilationAsync(await EditAsync(solution, document, old, replacement));
        session.Change(_ => edited);

        Assert.NotEqual(before, session.Fresh());
        Assert.Equal(session.Fresh(), session.Kept());
    }

    private Solution NewSolution(AdhocWorkspace workspace) =>
        workspace.CurrentSolution
            .AddProject(NewProject(_library, "Library", []))
            .AddProject(NewProject(_app, "App", [new ProjectReference(_library)]))
            .AddDocument(DocumentId.CreateNewId(_library), "Library.cs", SourceText.From(Library), filePath: "Library.cs")
            .AddDocument(DocumentId.CreateNewId(_app), "Registrations.cs", SourceText.From(Registrations), filePath: "Registrations.cs")
            .AddDocument(DocumentId.CreateNewId(_app), "Jobs.cs", SourceText.From(Jobs), filePath: "Jobs.cs");

    private static ProjectInfo NewProject(ProjectId id, string name, IEnumerable<ProjectReference> projectReferences) =>
        ProjectInfo.Create(
            id,
            VersionStamp.Create(),
            name,
            name,
            LanguageNames.CSharp,
            compilationOptions: GeneratorHarness.Options,
            parseOptions: EditSession.ParseOptions,
            projectReferences: projectReferences,
            metadataReferences: GeneratorHarness.References);

    private async Task<CSharpCompilation> AppCompilationAsync(Solution solution)
    {
        Project app = solution.GetProject(_app) ?? throw new InvalidOperationException("The solution has no App project.");
        Compilation? compilation = await app.GetCompilationAsync(TestContext.Current.CancellationToken);

        return compilation as CSharpCompilation ?? throw new InvalidOperationException("The App project has no C# compilation.");
    }

    private static async Task<Solution> EditAsync(Solution solution, string documentName, string old, string replacement)
    {
        Document document = solution.Projects.SelectMany(project => project.Documents).Single(candidate => candidate.Name == documentName);
        SourceText text = await document.GetTextAsync(TestContext.Current.CancellationToken);

        return solution.WithDocumentText(document.Id, SourceText.From(text.ToString().Replace(old, replacement, StringComparison.Ordinal)));
    }
}
