using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Lamina.Generator.Tests;

public class EditReuseTests
{
    private const string Registrations = """
        using Microsoft.Extensions.DependencyInjection;
        using Lamina;

        namespace App;

        public static partial class Registrations
        {
            public static int Count()
            {
                return 1;
            }

            [Scan(AssignableTo = typeof(IHandler<>))]
            [Decorate(typeof(IHandler<>), typeof(Logging<>))]
            public static partial void Add(IServiceCollection services);
        }

        """;

    private const string Caller = """
        namespace App;

        public static class Caller
        {
            public static object? Resolve(System.IServiceProvider provider)
            {
                string name = IHandler<int>.Name;
                return provider.GetService(typeof(Clock)) ?? name;
            }
        }

        """;

    private const string Services = """
        namespace App;

        public interface IHandler<T>
        {
            static string Name => "handler";
        }

        public sealed class Clock;
        public sealed class Handler(Clock clock) : IHandler<string>;
        public sealed class Store<T> : IHandler<T>;
        public sealed class Logging<T>(IHandler<T> inner) : IHandler<T>;

        """;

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

    private const string LibraryScan = """
        using Microsoft.Extensions.DependencyInjection;
        using Lamina;

        namespace App;

        public static partial class Registrations
        {
            [Scan(FromAssemblyOf = typeof(Platform.IJob), AssignableTo = typeof(Platform.IJob))]
            public static partial void Add(IServiceCollection services);
        }

        """;

    [Theory]
    [InlineData(0, "return 1;", "return 2;")]
    [InlineData(1, "?? name;", "?? name.Trim();")]
    [InlineData(2, "\"handler\"", "\"renamed\"")]
    public void EditInsideAMemberBodyThatNamesNoOtherGenericTypeReusesTheGeneratedCode(int sourceIndex, string old, string replacement)
    {
        EditSession session = EditSession.Open(Registrations, Caller, Services);
        string before = session.Kept();

        session.Edit(sourceIndex, old, replacement);

        Assert.True(session.LastRunReusedItsOutput);
        Assert.Equal(before, session.Fresh());
    }

    [Theory]
    [InlineData(2, "public sealed class Clock;", "public sealed class Clock; public sealed class Second : IHandler<string>;")]
    [InlineData(2, "Logging<T>(IHandler<T> inner)", "Logging<T>(Clock clock)")]
    [InlineData(0, "[Decorate(typeof(IHandler<>), typeof(Logging<>))]", "")]
    [InlineData(1, "IHandler<int>.Name", "IHandler<long>.Name")]
    [InlineData(1, "string name =", "static void IHandler<T>() { } string name =")]
    public void EditThatChangesWhatANewRunGeneratesIsGeneratedAgain(int sourceIndex, string old, string replacement)
    {
        EditSession session = EditSession.Open(Registrations, Caller, Services);
        string before = session.Kept();

        session.Edit(sourceIndex, old, replacement);

        Assert.NotEqual(before, session.Fresh());
        Assert.Equal(session.Fresh(), session.Kept());
    }

    [Fact]
    public void BodyEditAboveAReportedAttributeMovesItsDiagnosticWithIt()
    {
        EditSession session = EditSession.Open(
            Registrations.Replace("typeof(IHandler<>))]", "typeof(System.IDisposable))]", StringComparison.Ordinal),
            Caller,
            Services);
        string before = session.Kept();

        session.Edit(0, "return 1;", $"int one = 1;{Environment.NewLine}        return one;");

        Assert.NotEqual(before, session.Fresh());
        Assert.Equal(session.Fresh(), session.Kept());
    }

    [Fact]
    public void BodyEditInAReferencedProjectReusesTheGeneratedCode()
    {
        EditSession session = EditSession.OpenWithLibrary(Library, LibraryScan);
        string before = session.Kept();

        session.EditLibrary("return 1;", "return 2;");

        Assert.True(session.LastRunReusedItsOutput);
        Assert.Equal(before, session.Fresh());
    }

    [Fact]
    public void NewClassInAReferencedProjectIsGeneratedAgain()
    {
        EditSession session = EditSession.OpenWithLibrary(Library, LibraryScan);
        string before = session.Kept();

        session.EditLibrary("public interface IJob;", "public interface IJob; public sealed class Hourly : IJob;");

        Assert.NotEqual(before, session.Fresh());
        Assert.Equal(session.Fresh(), session.Kept());
    }

    [Fact]
    public void AddedFileThatDeclaresAScannedClassIsGeneratedAgain()
    {
        EditSession session = EditSession.Open(Registrations, Caller, Services);
        string before = session.Kept();

        session.Change(compilation => compilation.AddSyntaxTrees(
            EditSession.Parse("namespace App; public sealed class Added : IHandler<string>;", "Added.cs")));

        Assert.NotEqual(before, session.Fresh());
        Assert.Equal(session.Fresh(), session.Kept());
    }

    [Fact]
    public void RenamedAssemblyThatAnAssemblyNameFilterNoLongerMatchesIsGeneratedAgain()
    {
        EditSession session = EditSession.Open(
            Registrations.Replace("[Scan(", "[Scan(AssemblyNameFilter = \"App\", ", StringComparison.Ordinal),
            Caller,
            Services);
        string before = session.Kept();

        session.Change(compilation => compilation.WithAssemblyName("Renamed"));

        Assert.NotEqual(before, session.Fresh());
        Assert.Equal(session.Fresh(), session.Kept());
    }

    [Fact]
    public void RenamedFileThatReordersTwoMethodsOfOneHintNameIsGeneratedAgain()
    {
        string lowerCased = Registrations
            .Replace("class Registrations", "class registrations", StringComparison.Ordinal)
            .Replace("[Decorate(typeof(IHandler<>), typeof(Logging<>))]", string.Empty, StringComparison.Ordinal);
        EditSession session = EditSession.Open(Registrations, lowerCased, Caller, Services);
        string before = session.Kept();

        session.Change(compilation => compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees[0],
            compilation.SyntaxTrees[0].WithFilePath("Last.cs")));

        Assert.NotEqual(before, session.Fresh());
        Assert.Equal(session.Fresh(), session.Kept());
    }

    [Fact]
    public void AliasThatHidesAReferencedProjectFromItsScanIsGeneratedAgain()
    {
        EditSession session = EditSession.OpenWithLibrary(Library, LibraryScan);
        string before = session.Kept();

        session.Change(compilation =>
        {
            CompilationReference library = compilation.References.OfType<CompilationReference>().Single();

            return compilation.ReplaceReference(library, library.WithAliases(["platform"]));
        });

        Assert.NotEqual(before, session.Fresh());
        Assert.Equal(session.Fresh(), session.Kept());
    }
}
