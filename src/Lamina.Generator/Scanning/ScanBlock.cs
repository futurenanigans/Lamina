using Lamina.Generator.Emission;
using Lamina.Generator.Rules;

namespace Lamina.Generator.Scanning;

internal sealed record ScanBlock(ScanRule Rule, ScanResult Result) : Block
{
    public override void WriteTo(CodeWriter writer, string services)
    {
        writer.Line($"// [Scan] from {Rule.Origin}");
        foreach (string skipped in Result.Skipped)
        {
            writer.Line($"// {skipped}");
        }

        foreach (Registration registration in Result.Registrations)
        {
            writer.Line(registration.Statement(services));
        }

        foreach (HandlerCall call in Result.HandlerCalls)
        {
            writer.Line(call.Statement(services));
        }
    }
}
