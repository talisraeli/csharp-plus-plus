namespace Cspp.Results.Tests;

/// <content>
/// Tests for <c>Result.Combine</c> and <c>Result.CombineAll</c>.
/// </content>
public partial class ResultExtensionsTests
{
    [Test]
    public void Combine_AllSuccesses_ReturnsSuccess()
    {
        Result combined = Result.Combine(Result.Success, Result.Success);

        Assert.That(combined.IsSuccess, Is.True);
    }

    [Test]
    public void Combine_NoResults_ReturnsSuccess()
    {
        Result combined = Result.Combine(Array.Empty<Result>());

        Assert.That(combined.IsSuccess, Is.True);
    }

    [Test]
    public void Combine_SeveralFailures_ReturnsFirstFailure()
    {
        Result combined = Result.Combine(Result.Success, ParseFailure, NegativeFailure);

        Assert.That(combined, Is.EqualTo((Result)ParseFailure));
    }

    [Test]
    public void Combine_DefaultResult_ReturnsUninitializedFailure()
    {
        Result combined = Result.Combine(Result.Success, default(Result));

        Assert.That(combined, Is.EqualTo((Result)Failure.Uninitialized));
    }

    [Test]
    public void Combine_FailureFound_StopsReading()
    {
        int read = 0;

        IEnumerable<Result> Results()
        {
            read++;
            yield return ParseFailure;
            read++;
            yield return Result.Success;
        }

        Result.Combine(Results());

        Assert.That(read, Is.EqualTo(1));
    }

    [Test]
    public void Combine_WithNullResults_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Result.Combine((IEnumerable<Result>)null!),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("results"));
    }

    [Test]
    public void CombineWithValues_AllSuccesses_ReturnsValuesInOrder()
    {
        Result<IReadOnlyList<int>> combined = Result.Combine<int>(1, 2, 3);

        Assert.That(combined.GetValueOrDefault(), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void CombineWithValues_NoResults_ReturnsEmptyList()
    {
        Result<IReadOnlyList<int>> combined = Result.Combine(Array.Empty<Result<int>>());

        Assert.That(combined.GetValueOrDefault(), Is.Empty);
    }

    [Test]
    public void CombineWithValues_NullSuccessValue_KeepsIt()
    {
        Result<IReadOnlyList<string?>> combined = Result.Combine<string?>("a", (string?)null);

        Assert.That(combined.GetValueOrDefault(), Is.EqualTo(new[] { "a", null }));
    }

    [Test]
    public void CombineWithValues_SeveralFailures_ReturnsFirstFailure()
    {
        Result<IReadOnlyList<int>> combined = Result.Combine(Parse("1"), Parse("abc"), Parse("-1").Bind(Positive));

        Assert.That(FailureOf(combined), Is.SameAs(ParseFailure));
    }

    [Test]
    public void CombineWithValues_FailureFound_StopsReading()
    {
        int read = 0;

        IEnumerable<Result<int>> Results()
        {
            read++;
            yield return ParseFailure;
            read++;
            yield return 1;
        }

        Result.Combine(Results());

        Assert.That(read, Is.EqualTo(1));
    }

    [Test]
    public void CombineWithValues_WithNullResults_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Result.Combine((IEnumerable<Result<int>>)null!),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("results"));
    }

    [Test]
    public void CombineAll_AllSuccesses_ReturnsSuccess()
    {
        Result combined = Result.CombineAll(Result.Success, Result.Success);

        Assert.That(combined.IsSuccess, Is.True);
    }

    [Test]
    public void CombineAll_OneFailure_ReturnsThatFailure()
    {
        Result combined = Result.CombineAll(Result.Success, ParseFailure);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(combined.TryGetValue(out Failure? failure), Is.True);
            Assert.That(failure, Is.SameAs(ParseFailure));
        }
    }

    [Test]
    public void CombineAll_SeveralFailures_ReturnsAggregateFailureInOrder()
    {
        Result combined = Result.CombineAll(ParseFailure, Result.Success, NegativeFailure);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(combined.TryGetValue(out Failure? failure), Is.True);
            Assert.That(failure, Is.TypeOf<AggregateFailure>());
            Assert.That(((AggregateFailure)failure!).Failures, Is.EqualTo(new[] { ParseFailure, NegativeFailure }));
        }
    }

    [Test]
    public void CombineAll_WithAggregateFailure_FlattensIt()
    {
        Result inner = Result.CombineAll(ParseFailure, NegativeFailure);

        Result combined = Result.CombineAll(inner, Failure.Unknown);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(combined.TryGetValue(out Failure? failure), Is.True);
            Assert.That(
                ((AggregateFailure)failure!).Failures,
                Is.EqualTo(new[] { ParseFailure, NegativeFailure, Failure.Unknown }));
        }
    }

    [Test]
    public void CombineAll_WithOnlyAnAggregateFailure_ReturnsThatAggregate()
    {
        Result inner = Result.CombineAll(ParseFailure, NegativeFailure);

        Result combined = Result.CombineAll(inner, Result.Success);

        Assert.That(combined, Is.EqualTo(inner));
    }

    [Test]
    public void CombineAll_OfValuesWithAggregateFailure_FlattensIt()
    {
        Result<int> inner = new AggregateFailure([ParseFailure, NegativeFailure]);

        Result<IReadOnlyList<int>> combined = Result.CombineAll(inner, 1, (Result<int>)Failure.Unknown);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(combined.TryGetValue(out Failure? failure), Is.True);
            Assert.That(
                ((AggregateFailure)failure!).Failures,
                Is.EqualTo(new[] { ParseFailure, NegativeFailure, Failure.Unknown }));
        }
    }

    [Test]
    public void CombineAll_WithNullResults_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Result.CombineAll((IEnumerable<Result>)null!),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("results"));
    }

    [Test]
    public void CombineAllWithValues_AllSuccesses_ReturnsValuesInOrder()
    {
        Result<IReadOnlyList<int>> combined = Result.CombineAll(Parse("1"), Parse("2"));

        Assert.That(combined.GetValueOrDefault(), Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public void CombineAllWithValues_OneFailure_ReturnsThatFailure()
    {
        Result<IReadOnlyList<int>> combined = Result.CombineAll(Parse("1"), Parse("abc"));

        Assert.That(FailureOf(combined), Is.SameAs(ParseFailure));
    }

    [Test]
    public void CombineAllWithValues_SeveralFailures_ReturnsAggregateFailureInOrder()
    {
        Result<IReadOnlyList<int>> combined =
            Result.CombineAll(Parse("abc"), Parse("1"), Parse("-1").Bind(Positive));

        Assert.That(
            FailureOf(combined),
            Is.EqualTo(new AggregateFailure([ParseFailure, NegativeFailure])));
    }

    [Test]
    public void CombineAllWithValues_WithNullResults_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Result.CombineAll((IEnumerable<Result<int>>)null!),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("results"));
    }

    [Test]
    public void CombineWithValues_FromList_ReturnsValuesInOrder()
    {
        List<Result<int>> results = [1, 2, 3];

        Result<IReadOnlyList<int>> combined = Result.Combine(results);

        Assert.That(combined.GetValueOrDefault(), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void CombineAll_FromList_SeveralFailures_ReturnsAggregateFailureInOrder()
    {
        List<Result> results = [ParseFailure, Result.Success, NegativeFailure];

        Result combined = Result.CombineAll(results);

        Assert.That(combined, Is.EqualTo((Result)new AggregateFailure([ParseFailure, NegativeFailure])));
    }

    [Test]
    public void CombineAllWithValues_FromList_FailureBeforeSuccesses_ReturnsThatFailure()
    {
        List<Result<int>> results = [Parse("abc"), Parse("1"), Parse("2")];

        Result<IReadOnlyList<int>> combined = Result.CombineAll(results);

        Assert.That(FailureOf(combined), Is.SameAs(ParseFailure));
    }

    [Test]
    public void CombineWithValues_FromSpan_ReturnsReadOnlyValues()
    {
        Result<IReadOnlyList<int>> combined = Result.Combine<int>(1, 2);

        Assert.That(combined.GetValueOrDefault(), Is.Not.InstanceOf<int[]>());
    }

    [Test]
    public void CombineAll_OneFailure_ReturnsSameFailure()
    {
        Result combined = Result.CombineAll(Result.Success, NegativeFailure, Result.Success);

        Assert.That(combined, Is.EqualTo((Result)NegativeFailure));
    }

    [Test]
    public void Combine_AllSuccesses_DoesNotAllocate()
    {
        static int Run(int iterations)
        {
            int successes = 0;
            for (int i = 0; i < iterations; i++)
            {
                if (Result.Combine(Result.Success, Result.Success, Result.Success).IsSuccess)
                {
                    successes++;
                }
            }

            return successes;
        }

        Assert.That(Allocations.Fewest(static () => Run(10_000)), Is.Zero);
    }

    [Test]
    public void CombineAll_AllSuccessesOrOneFailure_DoesNotAllocate()
    {
        static int Run(int iterations)
        {
            int failures = 0;
            for (int i = 0; i < iterations; i++)
            {
                if (Result.CombineAll(Result.Success, Result.Success).IsFailure)
                {
                    failures++;
                }

                if (Result.CombineAll(Result.Success, ParseFailure, Result.Success).IsFailure)
                {
                    failures++;
                }
            }

            return failures;
        }

        Assert.That(Allocations.Fewest(static () => Run(10_000)), Is.Zero);
    }

    [Test]
    public void CombineWithValues_Failure_DoesNotAllocate()
    {
        static int Run(int iterations)
        {
            int failures = 0;
            for (int i = 0; i < iterations; i++)
            {
                Result<int> failed = ParseFailure;
                if (Result.Combine<int>(1, failed, 3).IsFailure)
                {
                    failures++;
                }

                if (Result.CombineAll<int>(1, failed, 3).IsFailure)
                {
                    failures++;
                }
            }

            return failures;
        }

        Assert.That(Allocations.Fewest(static () => Run(10_000)), Is.Zero);
    }
}