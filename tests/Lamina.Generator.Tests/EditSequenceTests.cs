using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Lamina.Generator.Tests;

/// <summary>Replays seeded random sequences of edits on one kept driver. Each edit switches one property of the project
/// on or off, so a sequence passes through states with and without diagnostics, closed forms and scanned classes.</summary>
public class EditSequenceTests
{
    private const int EditsPerSequence = 60;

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

            [Scan(FromAssemblyOf = typeof(Platform.IJob), AssignableTo = typeof(Platform.IJob))]
            public static partial void AddJobs(IServiceCollection services);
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

    private static readonly SyntaxTree s_addedFile = EditSession.Parse("namespace App; public sealed class Added : IHandler<string>;", "Added.cs");

    private static readonly (string Name, Action<EditSession> Apply)[] s_edits =
    [
        ("line above the attributes", session => session.Toggle(0, "return 1;", "int one = 1;\n        return one;")),
        ("#line above the attributes", session => session.Toggle(0, "    public static int Count()", "#line 200\n    public static int Count()")),
        ("scan that selects nothing", session => session.Toggle(0, "[Scan(AssignableTo = typeof(IHandler<>))]", "[Scan(AssignableTo = typeof(System.IDisposable))]")),
        ("decoration", session => session.Toggle(0, "[Decorate(typeof(IHandler<>), typeof(Logging<>))]", "/* undecorated */")),
        ("caller body", session => session.Toggle(1, "?? name;", "?? name.Trim();")),
        ("closed form named in a body", session => session.Toggle(1, "IHandler<int>.Name", "IHandler<long>.Name")),
        ("local function that hides the service", session => session.Toggle(1, "string name =", "static void IHandler<T>() { } string name =")),
        ("#nullable in a body", session => session.Toggle(1, "return provider", "\n#nullable disable\n        return provider")),
        ("expression body", session => session.Toggle(2, "\"handler\"", "\"renamed\"")),
        ("scanned class", session => session.Toggle(2, "public sealed class Clock;", "public sealed class Clock; public sealed class Second : IHandler<string>;")),
        ("decorator constructor", session => session.Toggle(2, "Logging<T>(IHandler<T> inner)", "Logging<T>(Clock clock)")),
        ("#nullable above a declaration", session => session.Toggle(2, "public sealed class Handler(", "\n#nullable disable\npublic sealed class Handler(")),
        ("comment above a declaration", session => session.Toggle(2, "public sealed class Store<T>", "// stored\npublic sealed class Store<T>")),
        ("file", session => session.Change(ToggleAddedFile)),
        ("nullable context", session => session.Change(ToggleNullableContext)),
        ("library body", session => session.ToggleLibrary("return 1;", "return 2;")),
        ("library class", session => session.ToggleLibrary("public interface IJob;", "public interface IJob; public sealed class Hourly : IJob;")),
    ];

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void KeptDriverGeneratesWhatANewDriverGeneratesAfterEveryEditOfASequence(int seed)
    {
        var random = new Random(seed);
        EditSession session = EditSession.OpenWithLibrary(Library, Registrations, Caller, Services);
        var applied = new List<string>();
        int reused = 0;

        for (int edit = 0; edit < EditsPerSequence; edit++)
        {
            (string name, Action<EditSession> apply) = s_edits[random.Next(s_edits.Length)];
            apply(session);
            applied.Add(name);
            reused += session.LastRunReusedItsOutput ? 1 : 0;

            Assert.True(session.Fresh() == session.Kept(), $"Seed {seed} differs after: {string.Join("; ", applied)}");
        }

        Assert.InRange(reused, 1, EditsPerSequence - 1);
    }

    private static CSharpCompilation ToggleAddedFile(CSharpCompilation compilation) =>
        compilation.ContainsSyntaxTree(s_addedFile) ? compilation.RemoveSyntaxTrees(s_addedFile) : compilation.AddSyntaxTrees(s_addedFile);

    private static CSharpCompilation ToggleNullableContext(CSharpCompilation compilation) =>
        compilation.WithOptions(compilation.Options.WithNullableContextOptions(
            compilation.Options.NullableContextOptions == NullableContextOptions.Enable ? NullableContextOptions.Disable : NullableContextOptions.Enable));
}
