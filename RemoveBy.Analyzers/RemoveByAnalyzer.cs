using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Immutable;
using System.Globalization;

namespace RemoveBy.Analyzers;

/// <summary>
/// Reports <c>[RemoveBy]</c> attributes whose date has been reached, and ones whose date cannot be read.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RemoveByAnalyzer : DiagnosticAnalyzer
{
    internal const string AttributeMetadataName = "RemoveBy.RemoveByAttribute";
    internal const string DateFormat = "yyyy-MM-dd";

    public static readonly DiagnosticDescriptor RemovalDue = new(
        id: "RB0001",
        title: "Code is due for removal",
        messageFormat: "Removal date {0} has been reached: {1}",
        category: "Maintainability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The code is marked with [RemoveBy] and today is on or after its removal date. Remove it, or move the date and say why in the message.");

    public static readonly DiagnosticDescriptor InvalidDate = new(
        id: "RB0002",
        title: "RemoveBy date is not a valid yyyy-MM-dd date",
        messageFormat: "'{0}' is not a valid RemoveBy date; use yyyy-MM-dd, for example 2027-03-31",
        category: "Maintainability",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The [RemoveBy] date must be a constant ISO date (yyyy-MM-dd), or the analyzer cannot tell when the code is due.");

    private readonly Func<DateTime> _today;

    public RemoveByAnalyzer()
        : this(static () => DateTime.Today)
    {
    }

    /// <param name="today">Returns the current date; only the date part is used. Lets tests pin "today".</param>
    public RemoveByAnalyzer(Func<DateTime> today)
    {
        _today = today ?? throw new ArgumentNullException(nameof(today));
    }

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(RemovalDue, InvalidDate);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(compilationContext =>
        {
            var attributeType = compilationContext.Compilation.GetTypeByMetadataName(AttributeMetadataName);
            if (attributeType is null)
            {
                return;
            }

            var today = _today().Date;
            compilationContext.RegisterSyntaxNodeAction(nodeContext => AnalyzeAttribute(nodeContext, attributeType, today), SyntaxKind.Attribute);
        });
    }

    private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context, INamedTypeSymbol attributeType, DateTime today)
    {
        var attribute = (AttributeSyntax)context.Node;
        if (attribute.ArgumentList is not { Arguments.Count: >= 2 } argumentList)
        {
            return;
        }

        if (context.SemanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor
            || !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, attributeType))
        {
            return;
        }

        var dateArgument = FindArgument(argumentList, "date", 0);
        var messageArgument = FindArgument(argumentList, "message", 1);

        var dateValue = context.SemanticModel.GetConstantValue(dateArgument.Expression, context.CancellationToken);
        var dateText = dateValue.HasValue ? dateValue.Value as string : null;
        if (dateText is null
            || !DateTime.TryParseExact(dateText, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var removeBy))
        {
            context.ReportDiagnostic(Diagnostic.Create(InvalidDate, dateArgument.GetLocation(), dateText ?? dateArgument.Expression.ToString()));
            return;
        }

        if (today < removeBy)
        {
            return;
        }

        var messageValue = context.SemanticModel.GetConstantValue(messageArgument.Expression, context.CancellationToken);
        var message = messageValue.HasValue && messageValue.Value is string { Length: > 0 } text ? text : "no message given";

        context.ReportDiagnostic(Diagnostic.Create(RemovalDue, attribute.GetLocation(), dateText, message));
    }

    /// <summary>Finds an argument by name (<c>message: "X"</c>) or, failing that, by position.</summary>
    private static AttributeArgumentSyntax FindArgument(AttributeArgumentListSyntax argumentList, string name, int position)
    {
        foreach (var argument in argumentList.Arguments)
        {
            if (argument.NameColon?.Name.Identifier.ValueText == name)
            {
                return argument;
            }
        }

        return argumentList.Arguments[position];
    }
}
