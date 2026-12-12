using System.Collections.Immutable;

using Cspp.Results.Analyzers;

using JetBrains.Annotations;

using Microsoft.CodeAnalysis;

namespace Cspp.Results.Tests;

[TestFixture]
[TestSubject(typeof(DiscardedResultAnalyzer))]
public class DiscardedResultAnalyzerTests
{
    private const string Members = """
        static Result Save() => Result.Success;
        static Result<int> Load() => 1;
        static Task<Result> SaveAsync() => Task.FromResult<Result>(Result.Success);
        static Task<Result<int>> LoadAsync() => Task.FromResult<Result<int>>(1);
        static ValueTask<Result> SaveValueAsync() => new(Result.Success);
        static Task DoAsync() => Task.CompletedTask;
        static int Count() => 1;
        static void Nothing() { }
        """;

    [Test]
    public void SupportedDiagnostics_WhenRead_ContainsEnabledWarningRule()
    {
        DiagnosticDescriptor rule = new DiscardedResultAnalyzer().SupportedDiagnostics.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rule.Id, Is.EqualTo(DiscardedResultAnalyzer.DiagnosticId));
            Assert.That(rule.DefaultSeverity, Is.EqualTo(DiagnosticSeverity.Warning));
            Assert.That(rule.IsEnabledByDefault, Is.True);
            Assert.That(rule.Category, Is.EqualTo("Usage"));
        }
    }

    [TestCase("Save();", "Save();")]
    [TestCase("Load();", "Load();")]
    [TestCase("Load().Map(x => x + 1);", "Load().Map(x => x + 1);")]
    [TestCase("Result.Try(() => Count());", "Result.Try(() => Count());")]
    [TestCase("await SaveAsync();", "await SaveAsync();")]
    [TestCase("await LoadAsync();", "await LoadAsync();")]
    [TestCase("await SaveValueAsync();", "await SaveValueAsync();")]
    [TestCase("await LoadAsync().Map(x => x + 1);", "await LoadAsync().Map(x => x + 1);")]
    public async Task Analyze_IgnoredResult_ReportsTheStatement(string statement, string expected)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(statement);

        Assert.That(diagnostics.Select(AnalyzerHarness.FlaggedText), Is.EqualTo(new[] { expected }));
    }

    [Test]
    public async Task Analyze_IgnoredResult_ReportsTypeAndMethodInMessage()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync("Load();");

        Assert.That(
            diagnostics.Single().GetMessage(),
            Is.EqualTo(
                "The 'Cspp.Results.Result<int>' returned by 'Sample.Load()' is ignored, so a failure would go unnoticed; check it, return it, or discard it with '_ ='"));
    }

    [TestCase("_ = Save();")]
    [TestCase("_ = await SaveAsync();")]
    [TestCase("Result r = Save();")]
    [TestCase("var r = Load();")]
    [TestCase("if (Save().IsFailure) { }")]
    [TestCase("Load().Match(x => x, f => 0);")]
    [TestCase("Save().ThrowIfFailureLike();")]
    [TestCase("Count();")]
    [TestCase("Nothing();")]
    [TestCase("DoAsync();")]
    [TestCase("await DoAsync();")]
    [TestCase("SaveAsync();")]
    [TestCase("var task = SaveAsync(); await task;")]
    [TestCase("Task.Run(() => Save());")]
    public async Task Analyze_ResultUsedOrNotAResult_ReportsNothing(string statement)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(statement.Replace("ThrowIfFailureLike", "ToString"));

        Assert.That(diagnostics, Is.Empty);
    }

    [Test]
    public async Task Analyze_WithoutResultsLibrary_ReportsNothing()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzerHarness.AnalyzeSourceAsync(
            new DiscardedResultAnalyzer(),
            """
            public static class Sample
            {
                public static int Count() => 1;

                public static void Run() { Count(); }
            }
            """,
            referenceResultsLibrary: false);

        Assert.That(diagnostics, Is.Empty);
    }

    private static Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string statement)
    {
        return AnalyzerHarness.AnalyzeSourceAsync(
            new DiscardedResultAnalyzer(),
            $$"""
            using System.Threading.Tasks;
            using Cspp.Results;

            public static class Sample
            {
                public static async Task Run()
                {
                    {{statement}}
                    await Task.CompletedTask;
                }

                {{Members}}
            }
            """);
    }
}