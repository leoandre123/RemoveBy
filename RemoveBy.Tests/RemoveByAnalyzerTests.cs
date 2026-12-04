using Microsoft.CodeAnalysis.Testing;
using RemoveBy.Analyzers;
using Xunit;

namespace RemoveBy.Tests;

public class RemoveByAnalyzerTests
{
    private static readonly DateTime Today = new(2026, 12, 4);

    private static DiagnosticResult RemovalDue(int location, string date, string message) =>
        new DiagnosticResult(RemoveByAnalyzer.RemovalDue).WithLocation(location).WithArguments(date, message);

    private static DiagnosticResult InvalidDate(int location, string date) =>
        new DiagnosticResult(RemoveByAnalyzer.InvalidDate).WithLocation(location).WithArguments(date);

    [Fact]
    public async Task Past_date_reports_RB0001_on_the_attribute()
    {
        const string source = """
            using RemoveBy;

            [{|#0:RemoveBy("2026-11-30", "One-off data repair")|}]
            internal class RepairTool { }
            """;

        await RemoveByTest.VerifyAsync(Today, source, RemovalDue(0, "2026-11-30", "One-off data repair"));
    }

    [Fact]
    public async Task Removal_date_today_reports_RB0001()
    {
        const string source = """
            using RemoveBy;

            [{|#0:RemoveBy("2026-12-04", "Temporary fix")|}]
            internal class RepairTool { }
            """;

        await RemoveByTest.VerifyAsync(Today, source, RemovalDue(0, "2026-12-04", "Temporary fix"));
    }

    [Fact]
    public async Task Future_date_reports_nothing()
    {
        const string source = """
            using RemoveBy;

            [RemoveBy("2026-12-05", "Temporary fix")]
            internal class RepairTool { }
            """;

        await RemoveByTest.VerifyAsync(Today, source);
    }

    [Theory]
    [InlineData("04/12/2026")]
    [InlineData("2026-02-30")]
    [InlineData("2026-1-5")]
    [InlineData("")]
    public async Task Unreadable_date_reports_RB0002_on_the_date_argument(string date)
    {
        var source = $$"""
            using RemoveBy;

            [RemoveBy({|#0:"{{date}}"|}, "Temporary fix")]
            internal class RepairTool { }
            """;

        await RemoveByTest.VerifyAsync(Today, source, InvalidDate(0, date));
    }

    [Fact]
    public async Task Named_arguments_in_any_order_are_read()
    {
        const string source = """
            using RemoveBy;

            internal class Tools
            {
                [{|#0:RemoveBy(message: "Temporary fix", date: "2026-01-01")|}]
                public void Repair() { }
            }
            """;

        await RemoveByTest.VerifyAsync(Today, source, RemovalDue(0, "2026-01-01", "Temporary fix"));
    }

    [Fact]
    public async Task Constant_date_is_resolved()
    {
        const string source = """
            using RemoveBy;

            internal static class Dates { public const string Q4 = "2026-10-01"; }

            internal class Tools
            {
                [{|#0:RemoveBy(Dates.Q4, "Temporary fix")|}]
                public int Value { get; set; }
            }
            """;

        await RemoveByTest.VerifyAsync(Today, source, RemovalDue(0, "2026-10-01", "Temporary fix"));
    }

    [Fact]
    public async Task Every_supported_target_is_analyzed()
    {
        const string source = """
            using RemoveBy;

            [{|#0:RemoveBy("2026-01-01", "A")|}] internal struct S { }
            [{|#1:RemoveBy("2026-01-01", "B")|}] internal interface I { }
            [{|#2:RemoveBy("2026-01-01", "C")|}] internal enum E { One }
            [{|#3:RemoveBy("2026-01-01", "D")|}] internal delegate void D();

            internal class C
            {
                [{|#4:RemoveBy("2026-01-01", "E")|}] private int _field;
                [{|#5:RemoveBy("2026-01-01", "F")|}] public C() { _field = 1; }
            }
            """;

        await RemoveByTest.VerifyAsync(
            Today,
            source,
            RemovalDue(0, "2026-01-01", "A"),
            RemovalDue(1, "2026-01-01", "B"),
            RemovalDue(2, "2026-01-01", "C"),
            RemovalDue(3, "2026-01-01", "D"),
            RemovalDue(4, "2026-01-01", "E"),
            RemovalDue(5, "2026-01-01", "F"));
    }

    [Fact]
    public async Task Another_attribute_named_RemoveBy_is_ignored()
    {
        const string source = """
            namespace Other
            {
                internal sealed class RemoveByAttribute : System.Attribute
                {
                    public RemoveByAttribute(string date, string message) { }
                }

                [Other.RemoveBy("2000-01-01", "X")]
                internal class C { }
            }
            """;

        await RemoveByTest.VerifyAsync(Today, source);
    }
}
