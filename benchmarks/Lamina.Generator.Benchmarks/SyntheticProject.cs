using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.Extensions.DependencyInjection;

namespace Lamina.Generator.Benchmarks;

/// <summary>The parsed trees of one synthetic application and the references it compiles against: the runtime's own
/// assemblies, Lamina, the DI abstractions and the contracts library as a metadata image. Also holds the second
/// version of each file an edit replaces and the file an edit adds.</summary>
internal sealed class SyntheticProject
{
    public static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Latest);

    private const int ClassesPerGroup = 3;

    private static readonly CSharpCompilationOptions s_options =
        new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);

    private static readonly Lazy<ImmutableArray<MetadataReference>> s_references = new(References);

    private readonly ImmutableArray<SyntaxTree> _trees;

    private SyntheticProject(
        ImmutableArray<SyntaxTree> trees,
        int methods,
        ImmutableArray<SyntaxTree> unrelatedFile,
        ImmutableArray<SyntaxTree> registrationFile,
        SyntaxTree addedHandler)
    {
        _trees = trees;
        Methods = methods;
        UnrelatedFile = unrelatedFile;
        RegistrationFile = registrationFile;
        AddedHandler = addedHandler;
    }

    public int Methods { get; }

    public ImmutableArray<SyntaxTree> UnrelatedFile { get; }

    public ImmutableArray<SyntaxTree> RegistrationFile { get; }

    public SyntaxTree AddedHandler { get; }

    public static SyntheticProject Create(int classes, int methods, Shape shape)
    {
        if (methods is not (1 or Sources.Features))
        {
            throw new ArgumentOutOfRangeException(nameof(methods), methods, "One method or one per feature.");
        }

        int groups = classes / ClassesPerGroup;
        int edited = groups / 2;
        ImmutableArray<SyntaxTree> unrelatedFile = [Parse(Sources.Service(edited, revision: 0)), Parse(Sources.Service(edited, revision: 1))];
        ImmutableArray<SyntaxTree> registrationFile =
        [
            Parse(Sources.Registration(0, methods, shape, revision: 0)),
            Parse(Sources.Registration(0, methods, shape, revision: 1)),
        ];

        ImmutableArray<SyntaxTree>.Builder trees = ImmutableArray.CreateBuilder<SyntaxTree>();
        for (int group = 0; group < groups; group++)
        {
            trees.Add(Parse(Sources.Handler(group)));
            trees.Add(group == edited ? unrelatedFile[0] : Parse(Sources.Service(group, revision: 0)));
        }

        trees.Add(Parse(Sources.Repository()));
        trees.Add(registrationFile[0]);
        for (int method = 1; method < methods; method++)
        {
            trees.Add(Parse(Sources.Registration(method, methods, shape, revision: 0)));
        }

        return new SyntheticProject(trees.ToImmutable(), methods, unrelatedFile, registrationFile, Parse(Sources.AddedHandler()));
    }

    public CSharpCompilation NewCompilation() => CSharpCompilation.Create("Shop", _trees, s_references.Value, s_options);

    private static SyntaxTree Parse(SourceFile file) => CSharpSyntaxTree.ParseText(file.Text, ParseOptions, file.Path, Encoding.UTF8);

    private static ImmutableArray<MetadataReference> References()
    {
        string runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        ImmutableArray<MetadataReference> platform =
        [
            .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Where(path => string.Equals(Path.GetDirectoryName(path), runtimeDirectory, StringComparison.OrdinalIgnoreCase))
                .Select(path => MetadataReference.CreateFromFile(path)),
        ];

        return
        [
            .. platform,
            MetadataReference.CreateFromFile(typeof(ScanAttribute).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(IServiceCollection).Assembly.Location),
            EmitLibrary(platform),
        ];
    }

    private static PortableExecutableReference EmitLibrary(ImmutableArray<MetadataReference> platform)
    {
        using var image = new MemoryStream();
        EmitResult result = CSharpCompilation.Create("Shop.Contracts", Sources.Library().Select(Parse), platform, s_options).Emit(image);
        if (!result.Success)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
        }

        return MetadataReference.CreateFromImage(image.ToArray());
    }
}
