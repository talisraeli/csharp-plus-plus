using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Cspp.Results.Analyzers;

/// <summary>
/// Reports a call whose <c>Result</c> or <c>Result&lt;T&gt;</c> is ignored, such as <c>Save();</c> or
/// <c>await SaveAsync();</c> as a statement: a failure it returns would go unnoticed. Assign the result, return it or
/// check it; to ignore it on purpose, discard it with <c>_ = Save();</c>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DiscardedResultAnalyzer : DiagnosticAnalyzer
{
    /// <summary>
    /// The ID of the diagnostic this analyzer reports, <c>CSPP0004</c>.
    /// </summary>
    public const string DiagnosticId = "CSPP0004";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A Result must not be ignored",
        messageFormat: "The '{0}' returned by '{1}' is ignored, so a failure would go unnoticed; check it, return it, or discard it with '_ ='",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A call that returns a Result reports failure through that value. Used as a statement, the value is dropped and a failure is silent.");

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (ResultsTypes.From(start.Compilation) is not { } types)
            {
                return;
            }

            start.RegisterOperationAction(operation => AnalyzeStatement(operation, types), OperationKind.ExpressionStatement);
        });
    }

    private static void AnalyzeStatement(OperationAnalysisContext context, ResultsTypes types)
    {
        IExpressionStatementOperation statement = (IExpressionStatementOperation)context.Operation;

        // A call, or the await of a call, used as a statement. An assignment, even to the discard _, is not either.
        IOperation expression = statement.Operation;
        IOperation call = expression is IAwaitOperation await ? await.Operation : expression;
        if (call is not IInvocationOperation invocation)
        {
            return;
        }

        bool ignoresResult = expression is IAwaitOperation
            ? types.IsTaskOfResult(invocation.Type!) && types.IsResult(expression.Type!)
            : types.IsResult(invocation.Type!);
        if (!ignoresResult)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(
            Rule,
            statement.Syntax.GetLocation(),
            expression.Type!.ToDisplayString(),
            invocation.TargetMethod.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)));
    }
}