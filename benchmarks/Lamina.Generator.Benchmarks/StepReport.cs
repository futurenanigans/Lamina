using System.Collections.Immutable;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Lamina.Generator.Benchmarks;

/// <summary>Prints, for each edit kind, why the driver says each tracked step of the generator ran and whether the
/// generated files differ from those of the run before the edit.</summary>
internal static class StepReport
{
    private const int Classes = 1000;

    public static void Write(TextWriter output)
    {
        output.WriteLine($"Microsoft.CodeAnalysis {typeof(CSharpCompilation).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion}");

        foreach (int methods in (int[])[1, Sources.Features])
        {
            foreach (Shape shape in (Shape[])[Shape.Scan, Shape.Combined])
            {
                SyntheticProject project = SyntheticProject.Create(Classes, methods, shape);
                output.WriteLine();
                output.WriteLine($"{Classes} classes, {methods} registration method(s), {shape}");

                EditorSession unchanged = EditorSession.Open(project, Edit.UnrelatedBody, trackSteps: true);
                ImmutableDictionary<string, string> before = GeneratedFiles(unchanged.LastRun());
                unchanged.RunUnchanged();
                WriteRun(output, "No edit", before, unchanged.LastRun());

                foreach (Edit edit in Enum.GetValues<Edit>())
                {
                    EditorSession session = EditorSession.Open(project, edit, trackSteps: true);
                    session.PrepareEdit();
                    before = GeneratedFiles(session.LastRun());
                    session.RunPrepared();
                    WriteRun(output, edit.ToString(), before, session.LastRun());

                    ImmutableArray<Diagnostic> errors = session.ErrorsWithGeneratedCode();
                    if (!errors.IsEmpty)
                    {
                        throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
                    }
                }

                output.WriteLine("  The project compiles without errors together with its generated files after every edit.");
            }
        }
    }

    private static void WriteRun(TextWriter output, string edit, ImmutableDictionary<string, string> before, GeneratorDriverRunResult run)
    {
        GeneratorRunResult result = run.Results.Single();
        ImmutableDictionary<string, string> after = GeneratedFiles(run);
        int changed = after.Count(file => !before.TryGetValue(file.Key, out string? text) || !string.Equals(text, file.Value, StringComparison.Ordinal))
            + before.Keys.Count(hintName => !after.ContainsKey(hintName));

        output.WriteLine($"  {edit}");
        output.WriteLine($"    output steps: {Reasons(result.TrackedOutputSteps)}");
        output.WriteLine($"    all tracked steps: {Reasons(result.TrackedSteps)}");
        output.WriteLine($"    generated files: {after.Count}, {after.Values.Sum(text => text.Length)} characters, {(changed == 0 ? "identical to the previous run" : $"{changed} differ from the previous run")}");
    }

    private static string Reasons(ImmutableDictionary<string, ImmutableArray<IncrementalGeneratorRunStep>> steps) =>
        string.Join(
            "; ",
            steps
                .OrderBy(step => step.Key, StringComparer.Ordinal)
                .Select(step => $"{step.Key}: " + string.Join(
                    ", ",
                    step.Value
                        .SelectMany(run => run.Outputs)
                        .GroupBy(produced => produced.Reason)
                        .OrderBy(reason => reason.Key)
                        .Select(reason => $"{reason.Key} x{reason.Count()}"))));

    private static ImmutableDictionary<string, string> GeneratedFiles(GeneratorDriverRunResult run) =>
        run.Results
            .SelectMany(result => result.GeneratedSources)
            .ToImmutableDictionary(source => source.HintName, source => source.SourceText.ToString(), StringComparer.Ordinal);
}
