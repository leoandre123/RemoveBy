using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using RemoveBy.Analyzers;

namespace RemoveBy.Tests;

/// <summary>
/// Runs <see cref="RemoveByAnalyzer"/> with a pinned "today", over source that references the real
/// <see cref="RemoveByAttribute"/>, as a consuming project would.
/// </summary>
internal sealed class RemoveByTest : CSharpAnalyzerTest<RemoveByAnalyzer, DefaultVerifier>
{
    private readonly DateTime _today;

    public RemoveByTest(DateTime today, string source)
    {
        _today = today;
        TestCode = source;
        TestState.AdditionalReferences.Add(typeof(RemoveByAttribute).Assembly);
    }

    public static Task VerifyAsync(DateTime today, string source, params DiagnosticResult[] expected)
    {
        var test = new RemoveByTest(today, source);
        test.ExpectedDiagnostics.AddRange(expected);
        return test.RunAsync();
    }

    protected override IEnumerable<DiagnosticAnalyzer> GetDiagnosticAnalyzers() => [new RemoveByAnalyzer(() => _today)];
}
