namespace Cspp.Results.Tests;

/// <content>
/// Tests for side effects, failure changes and conversions on a task of a result, the asynchronous members of the
/// non-generic <see cref="Result" />, <see cref="ValueTask{TResult}" /> members, and cancellation-token overloads.
/// </content>
public partial class ResultExtensionsTests
{
    [Test]
    public async Task TaskTap_OnSuccess_CallsActionAndKeepsResult()
    {
        int seen = 0;

        Result<int> result = await OkTask(5).Tap(value => seen = value);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(seen, Is.EqualTo(5));
            Assert.That(result.GetValueOrDefault(), Is.EqualTo(5));
        }
    }

    [Test]
    public async Task TaskTap_OnFailure_DoesNotCallAction()
    {
        bool called = false;

        Result<int> result = await FailedTask().Tap(_ => called = true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(called, Is.False);
            Assert.That(FailureOf(result), Is.SameAs(ParseFailure));
        }
    }

    [Test]
    public async Task TaskTapAsync_OnSuccess_AwaitsTheStep()
    {
        int seen = 0;

        Result<int> result = await OkTask(5).TapAsync(async value =>
        {
            await Task.Yield();
            seen = value;
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(seen, Is.EqualTo(5));
            Assert.That(result.GetValueOrDefault(), Is.EqualTo(5));
        }
    }

    [Test]
    public async Task TapAsync_OnResult_RunsOnlyForSuccess()
    {
        int calls = 0;
        Result<int> success = 1;
        Result<int> failure = ParseFailure;

        Result<int> kept = await success.TapAsync(_ =>
        {
            calls++;
            return Task.CompletedTask;
        });
        Result<int> skipped = await failure.TapAsync(_ =>
        {
            calls++;
            return Task.CompletedTask;
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(kept, Is.EqualTo(success));
            Assert.That(skipped, Is.EqualTo(failure));
        }
    }

    [Test]
    public async Task TaskTapFailure_OnFailure_CallsActionWithFailure()
    {
        Failure? seen = null;

        Result<int> result = await FailedTask().TapFailure(failure => seen = failure);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(seen, Is.SameAs(ParseFailure));
            Assert.That(FailureOf(result), Is.SameAs(ParseFailure));
        }
    }

    [Test]
    public async Task TaskTapFailure_OnSuccess_DoesNotCallAction()
    {
        bool called = false;

        await OkTask().TapFailure(_ => called = true);

        Assert.That(called, Is.False);
    }

    [Test]
    public async Task TaskMapFailure_OnFailure_ReturnsMappedFailure()
    {
        Result<int> result = await FailedTask().MapFailure(_ => NegativeFailure);

        Assert.That(FailureOf(result), Is.SameAs(NegativeFailure));
    }

    [Test]
    public async Task TaskMapFailure_OnSuccess_KeepsValue()
    {
        Result<int> result = await OkTask(3).MapFailure(_ => NegativeFailure);

        Assert.That(result.GetValueOrDefault(), Is.EqualTo(3));
    }

    [Test]
    public async Task TaskEnsure_WhenPredicateFails_ReturnsFailure()
    {
        Result<int> result = await OkTask(-1).Ensure(value => value >= 0, NegativeFailure);

        Assert.That(FailureOf(result), Is.SameAs(NegativeFailure));
    }

    [Test]
    public async Task TaskEnsure_WhenPredicateHolds_KeepsValue()
    {
        Result<int> result = await OkTask(1).Ensure(value => value >= 0, NegativeFailure);

        Assert.That(result.GetValueOrDefault(), Is.EqualTo(1));
    }

    [Test]
    public async Task TaskToResult_DropsTheValue()
    {
        Result success = await OkTask().ToResult();
        Result failure = await FailedTask().ToResult();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(success.IsSuccess, Is.True);
            Assert.That(failure, Is.EqualTo((Result)ParseFailure));
        }
    }

    [Test]
    public async Task TaskGetValueOrDefault_ReturnsValueOrDefault()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await OkTask(4).GetValueOrDefault(), Is.EqualTo(4));
            Assert.That(await FailedTask().GetValueOrDefault(), Is.EqualTo(0));
            Assert.That(await FailedTask().GetValueOrDefault(9), Is.EqualTo(9));
            Assert.That(await OkTask(4).GetValueOrDefault(9), Is.EqualTo(4));
        }
    }

    [Test]
    public void TaskMembers_WithNullArguments_ThrowAtCallTime()
    {
        Task<Result<int>> task = OkTask();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => task.Tap(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => task.TapAsync(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => task.TapFailure(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => task.MapFailure(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => task.Ensure(null!, NegativeFailure), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => task.Ensure(_ => true, null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => ((Task<Result<int>>)null!).ToResult(), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => ((Task<Result<int>>)null!).GetValueOrDefault(), Throws.TypeOf<ArgumentNullException>());
        }
    }

    [Test]
    public async Task MapAsyncWithToken_PassesTheToken()
    {
        using CancellationTokenSource source = new();
        Result<int> result = 2;
        CancellationToken seen = default;

        Result<int> mapped = await result.MapAsync(
            (value, token) =>
            {
                seen = token;
                return Task.FromResult(value * 2);
            },
            source.Token);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mapped.GetValueOrDefault(), Is.EqualTo(4));
            Assert.That(seen, Is.EqualTo(source.Token));
        }
    }

    [Test]
    public async Task BindAsyncWithToken_OnTaskOfResult_PassesTheTokenAndKeepsFailures()
    {
        using CancellationTokenSource source = new();
        CancellationToken seen = default;

        Result<int> bound = await OkTask(2).BindAsync(
            (value, token) =>
            {
                seen = token;
                return Task.FromResult<Result<int>>(value + 1);
            },
            source.Token);
        Result<int> failed = await FailedTask().BindAsync(
            (value, _) => Task.FromResult<Result<int>>(value),
            source.Token);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bound.GetValueOrDefault(), Is.EqualTo(3));
            Assert.That(seen, Is.EqualTo(source.Token));
            Assert.That(FailureOf(failed), Is.SameAs(ParseFailure));
        }
    }

    [Test]
    public async Task TaskMapAsyncWithToken_OnTaskOfResult_Maps()
    {
        Result<int> mapped = await OkTask(2).MapAsync((value, _) => Task.FromResult(value * 3), CancellationToken.None);

        Assert.That(mapped.GetValueOrDefault(), Is.EqualTo(6));
    }

    [Test]
    public async Task ValueTaskMembers_MapBindAndMatch()
    {
        ValueTask<Result<int>> ok = ValueTask.FromResult<Result<int>>(2);
        ValueTask<Result<int>> failed = ValueTask.FromResult<Result<int>>(ParseFailure);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await ok.Map(value => value + 1)).GetValueOrDefault(), Is.EqualTo(3));
            Assert.That((await ok.Bind(value => (Result<int>)(value * 5))).GetValueOrDefault(), Is.EqualTo(10));
            Assert.That(await ok.Match(value => $"v{value}", failure => failure.Code), Is.EqualTo("v2"));
            Assert.That(await failed.Match(value => $"v{value}", failure => failure.Code), Is.EqualTo("Parse.Invalid"));
            Assert.That(FailureOf(await failed.Map(value => value + 1)), Is.SameAs(ParseFailure));
            Assert.That(FailureOf(await failed.Bind(value => (Result<int>)value)), Is.SameAs(ParseFailure));
        }
    }

    [Test]
    public void ValueTaskMembers_WithNullDelegates_ThrowAtCallTime()
    {
        ValueTask<Result<int>> ok = ValueTask.FromResult<Result<int>>(2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => ok.Map((Func<int, int>)null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => ok.Bind((Func<int, Result<int>>)null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => ok.Match((Func<int, int>)null!, _ => 0), Throws.TypeOf<ArgumentNullException>());
        }
    }

    [Test]
    public async Task NonGenericAsync_OnSuccess_RunsTheSteps()
    {
        Result result = Result.Success;

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await result.MapAsync(() => Task.FromResult(7))).GetValueOrDefault(), Is.EqualTo(7));
            Assert.That((await result.BindAsync(() => Task.FromResult<Result>(Result.Success))).IsSuccess, Is.True);
            Assert.That((await result.BindAsync(() => Task.FromResult<Result<int>>(8))).GetValueOrDefault(), Is.EqualTo(8));
            Assert.That(
                await result.MatchAsync(() => Task.FromResult("ok"), failure => Task.FromResult(failure.Code)),
                Is.EqualTo("ok"));
        }
    }

    [Test]
    public async Task NonGenericAsync_OnFailure_SkipsTheSteps()
    {
        Result result = ParseFailure;
        bool called = false;

        Result<int> mapped = await result.MapAsync(() =>
        {
            called = true;
            return Task.FromResult(7);
        });
        Result bound = await result.BindAsync(() =>
        {
            called = true;
            return Task.FromResult<Result>(Result.Success);
        });
        Result tapped = await result.TapAsync(() =>
        {
            called = true;
            return Task.CompletedTask;
        });
        string matched = await result.MatchAsync(() => Task.FromResult("ok"), failure => Task.FromResult(failure.Code));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(called, Is.False);
            Assert.That(FailureOf(mapped), Is.SameAs(ParseFailure));
            Assert.That(bound, Is.EqualTo(result));
            Assert.That(tapped, Is.EqualTo(result));
            Assert.That(matched, Is.EqualTo("Parse.Invalid"));
        }
    }

    [Test]
    public async Task NonGenericTapAsync_OnSuccess_AwaitsTheStep()
    {
        bool ran = false;
        Result result = Result.Success;

        Result tapped = await result.TapAsync(async () =>
        {
            await Task.Yield();
            ran = true;
        });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ran, Is.True);
            Assert.That(tapped.IsSuccess, Is.True);
        }
    }

    [Test]
    public async Task TaskOfNonGenericResult_ChainsWithOneAwait()
    {
        string log = string.Empty;

        Result<int> chained = await SuccessTask()
            .Tap(() => log += "tap;")
            .Bind(() => Result.Success)
            .Map(() => 21)
            .Map(value => value * 2);
        Result failed = await FailedNonGenericTask()
            .Tap(() => log += "skipped;")
            .TapFailure(failure => log += failure.Code + ";")
            .MapFailure(_ => NegativeFailure);
        string matched = await FailedNonGenericTask().Match(() => "ok", failure => failure.Code);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(chained.GetValueOrDefault(), Is.EqualTo(42));
            Assert.That(failed, Is.EqualTo((Result)NegativeFailure));
            Assert.That(matched, Is.EqualTo("Parse.Invalid"));
            Assert.That(log, Is.EqualTo("tap;Parse.Invalid;"));
        }
    }

    [Test]
    public async Task TaskOfNonGenericResult_AsyncSteps()
    {
        Result<int> mapped = await SuccessTask().MapAsync(() => Task.FromResult(3));
        Result bound = await SuccessTask().BindAsync(() => Task.FromResult<Result>(ParseFailure));
        Result<int> boundValue = await SuccessTask().BindAsync(() => Task.FromResult<Result<int>>(4));
        string matched = await FailedNonGenericTask().MatchAsync(
            () => Task.FromResult("ok"),
            failure => Task.FromResult(failure.Code));
        bool tapped = false;
        await SuccessTask().TapAsync(() =>
        {
            tapped = true;
            return Task.CompletedTask;
        });
        Result<int> bindValue = await SuccessTask().Bind(() => (Result<int>)5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(mapped.GetValueOrDefault(), Is.EqualTo(3));
            Assert.That(bound, Is.EqualTo((Result)ParseFailure));
            Assert.That(boundValue.GetValueOrDefault(), Is.EqualTo(4));
            Assert.That(matched, Is.EqualTo("Parse.Invalid"));
            Assert.That(tapped, Is.True);
            Assert.That(bindValue.GetValueOrDefault(), Is.EqualTo(5));
        }
    }

    [Test]
    public void NonGenericAsyncMembers_WithNullArguments_ThrowAtCallTime()
    {
        Result result = Result.Success;
        Task<Result> task = SuccessTask();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => result.MapAsync((Func<Task<int>>)null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => result.BindAsync((Func<Task<Result>>)null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => result.TapAsync(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => task.Tap(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => task.Map((Func<int>)null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => ((Task<Result>)null!).MapFailure(failure => failure), Throws.TypeOf<ArgumentNullException>());
        }
    }

    private static Task<Result<int>> OkTask(int value = 1) => Task.FromResult<Result<int>>(value);

    private static Task<Result<int>> FailedTask() => Task.FromResult<Result<int>>(ParseFailure);

    private static Task<Result> SuccessTask() => Task.FromResult<Result>(Result.Success);

    private static Task<Result> FailedNonGenericTask() => Task.FromResult<Result>(ParseFailure);
}