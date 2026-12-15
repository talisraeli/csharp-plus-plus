namespace Cspp.Results.Tests;

/// <content>
/// Tests for <c>Recover</c>, <c>OrElse</c>, <c>GetValueOrThrow</c>, action <c>Match</c>, <c>Result.From</c>,
/// <c>Flatten</c> and <c>Zip</c>.
/// </content>
public partial class ResultExtensionsTests
{
    [Test]
    public void Recover_WithValue_OnFailure_ReturnsTheValue()
    {
        Result<int> result = ParseFailure;

        Assert.That(result.Recover(7).GetValueOrDefault(), Is.EqualTo(7));
    }

    [Test]
    public void Recover_WithValue_OnSuccess_ReturnsTheSameResult()
    {
        Result<int> result = 1;

        Assert.That(result.Recover(7), Is.EqualTo(result));
    }

    [Test]
    public void Recover_WithFunction_OnFailure_PassesTheFailure()
    {
        Result<int> result = ParseFailure;
        Failure? seen = null;

        Result<int> recovered = result.Recover(failure =>
        {
            seen = failure;
            return 7;
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(recovered.GetValueOrDefault(), Is.EqualTo(7));
            Assert.That(seen, Is.SameAs(ParseFailure));
        }
    }

    [Test]
    public void Recover_WithFunction_OnSuccess_DoesNotCallIt()
    {
        Result<int> result = 1;
        bool called = false;

        Result<int> recovered = result.Recover(_ =>
        {
            called = true;
            return 7;
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(recovered, Is.EqualTo(result));
            Assert.That(called, Is.False);
        }
    }

    [Test]
    public void Recover_WithNullFunction_ThrowsArgumentNullException()
    {
        Result<int> result = 1;

        Assert.That(
            () => result.Recover((Func<Failure, int>)null!),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("recover"));
    }

    [Test]
    public void OrElse_OnFailure_ReturnsTheFallback()
    {
        Result<int> result = ParseFailure;

        Assert.That(result.OrElse(_ => NegativeFailure), Is.EqualTo((Result<int>)NegativeFailure));
    }

    [Test]
    public void OrElse_OnSuccess_DoesNotCallTheFallback()
    {
        Result<int> result = 1;
        bool called = false;

        Result<int> chosen = result.OrElse(_ =>
        {
            called = true;
            return 2;
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(chosen, Is.EqualTo(result));
            Assert.That(called, Is.False);
        }
    }

    [Test]
    public void OrElse_WithNullFallback_ThrowsArgumentNullException()
    {
        Result<int> result = 1;

        Assert.That(
            () => result.OrElse(null!),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("fallback"));
    }

    [Test]
    public void GetValueOrThrow_OnSuccess_ReturnsTheValue()
    {
        Result<int> result = 42;

        Assert.That(result.GetValueOrThrow(), Is.EqualTo(42));
    }

    [Test]
    public void GetValueOrThrow_OnFailure_ThrowsFailureExceptionHoldingIt()
    {
        Result<int> result = ParseFailure;

        Assert.That(
            () => result.GetValueOrThrow(),
            Throws.TypeOf<FailureException>().With.Property("Failure").SameAs(ParseFailure));
    }

    [Test]
    public void GetValueOrThrow_OnDefaultResult_ThrowsWithUninitialized()
    {
        Result<int> result = default;

        Assert.That(
            () => result.GetValueOrThrow(),
            Throws.TypeOf<FailureException>().With.Property("Failure").SameAs(Failure.Uninitialized));
    }

    [Test]
    public void FailureException_WithNullFailure_ThrowsArgumentNullException()
    {
        Assert.That(() => new FailureException(null!), Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void FailureException_MessageDescribesTheFailure()
    {
        FailureException exception = new(ParseFailure);

        Assert.That(exception.Message, Does.Contain(ParseFailure.ToString()));
    }

    [Test]
    public void ThrowIfFailure_OnSuccess_DoesNotThrow()
    {
        Result result = Result.Success;

        Assert.That(() => result.ThrowIfFailure(), Throws.Nothing);
    }

    [Test]
    public void ThrowIfFailure_OnFailure_ThrowsFailureException()
    {
        Result result = ParseFailure;

        Assert.That(
            () => result.ThrowIfFailure(),
            Throws.TypeOf<FailureException>().With.Property("Failure").SameAs(ParseFailure));
    }

    [Test]
    public void MatchWithActions_OnSuccess_CallsOnlyOnSuccess()
    {
        Result<int> result = 5;
        int? seen = null;
        bool failed = false;

        result.Match(value => seen = value, _ => failed = true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(seen, Is.EqualTo(5));
            Assert.That(failed, Is.False);
        }
    }

    [Test]
    public void MatchWithActions_OnFailure_CallsOnlyOnFailure()
    {
        Result<int> result = ParseFailure;
        bool succeeded = false;
        Failure? seen = null;

        result.Match(_ => succeeded = true, failure => seen = failure);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(succeeded, Is.False);
            Assert.That(seen, Is.SameAs(ParseFailure));
        }
    }

    [Test]
    public void MatchWithActions_WithNullAction_ThrowsArgumentNullException()
    {
        Result<int> result = 5;

        Assert.That(
            () => result.Match((Action<int>)null!, _ => { }),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("onSuccess"));
    }

    [Test]
    public void MatchWithActions_OnNonGenericResult_CallsTheMatchingAction()
    {
        Result success = Result.Success;
        Result failure = ParseFailure;
        string log = string.Empty;

        success.Match(() => log += "ok;", _ => log += "fail;");
        failure.Match(() => log += "ok;", f => log += f.Code + ";");

        Assert.That(log, Is.EqualTo("ok;Parse.Invalid;"));
    }

    [Test]
    public void MatchWithFunctions_StillReturnsAValue()
    {
        Result<int> result = 5;

        string text = result.Match(value => value.ToString(), failure => failure.Error);

        Assert.That(text, Is.EqualTo("5"));
    }

    [Test]
    public void From_WithReference_ReturnsSuccessOrTheFailure()
    {
        string? present = "x";
        string? missing = null;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Result.From(present, ParseFailure).GetValueOrDefault(), Is.EqualTo("x"));
            Assert.That(Result.From(missing, ParseFailure), Is.EqualTo((Result<string>)ParseFailure));
        }
    }

    [Test]
    public void From_WithNullableValue_ReturnsSuccessOrTheFailure()
    {
        int? present = 3;
        int? missing = null;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Result.From(present, ParseFailure).GetValueOrDefault(), Is.EqualTo(3));
            Assert.That(Result.From(missing, ParseFailure), Is.EqualTo((Result<int>)ParseFailure));
        }
    }

    [Test]
    public void From_WithNullFailure_ThrowsArgumentNullException()
    {
        Assert.That(
            () => Result.From("x", null!),
            Throws.TypeOf<ArgumentNullException>().With.Property("ParamName").EqualTo("ifNull"));
    }

    [Test]
    public void Flatten_OfSuccessfulInner_ReturnsInner()
    {
        Result<Result<int>> nested = (Result<int>)5;

        Assert.That(nested.Flatten().GetValueOrDefault(), Is.EqualTo(5));
    }

    [Test]
    public void Flatten_OfFailedInner_ReturnsInnerFailure()
    {
        Result<Result<int>> nested = (Result<int>)ParseFailure;

        Assert.That(nested.Flatten(), Is.EqualTo((Result<int>)ParseFailure));
    }

    [Test]
    public void Flatten_OfFailedOuter_ReturnsOuterFailure()
    {
        Result<Result<int>> nested = NegativeFailure;

        Assert.That(nested.Flatten(), Is.EqualTo((Result<int>)NegativeFailure));
    }

    [Test]
    public void Zip_OfTwoSuccesses_ReturnsBothValues()
    {
        Result<int> first = 1;
        Result<string> second = "a";

        Assert.That(first.Zip(second).GetValueOrDefault(), Is.EqualTo((1, "a")));
    }

    [Test]
    public void Zip_WhenFirstFails_ReturnsFirstFailure()
    {
        Result<int> first = ParseFailure;
        Result<string> second = NegativeFailure;

        Assert.That(first.Zip(second), Is.EqualTo((Result<(int First, string Second)>)ParseFailure));
    }

    [Test]
    public void Zip_WhenOnlySecondFails_ReturnsSecondFailure()
    {
        Result<int> first = 1;
        Result<string> second = NegativeFailure;

        Assert.That(first.Zip(second), Is.EqualTo((Result<(int First, string Second)>)NegativeFailure));
    }

    [Test]
    public void ResultOfObject_ConvertsValuesAndFailuresToTheRightCase()
    {
        Result<object> value = "text";
        Result<object> failure = ParseFailure;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(value.IsSuccess, Is.True);
            Assert.That(failure.IsFailure, Is.True);
        }
    }
}