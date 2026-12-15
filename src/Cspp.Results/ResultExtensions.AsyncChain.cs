namespace Cspp.Results;

/// <content>
/// The rest of the asynchronous members: side effects, failure changes and conversions on a task of a result, the
/// non-generic <see cref="Result" />, <see cref="ValueTask{TResult}" />, and delegates that take a cancellation token.
/// </content>
public static partial class ResultExtensions
{
    extension<T>(Task<Result<T>> task)
    {
        /// <summary>
        /// Awaits the result and runs <paramref name="onSuccess" /> with the value if it is a success.
        /// </summary>
        /// <param name="onSuccess">Called with the success value.</param>
        /// <returns>A task that completes with the awaited result.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="onSuccess" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<T>> Tap(Action<T> onSuccess)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onSuccess);

            return Then(task, onSuccess, static (result, action) => result.Tap(action));
        }

        /// <summary>
        /// Awaits the result and runs <paramref name="onSuccess" /> with the value if it is a success, then awaits it.
        /// </summary>
        /// <param name="onSuccess">Called with the success value.</param>
        /// <returns>A task that completes with the awaited result.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="onSuccess" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<T>> TapAsync(Func<T, Task> onSuccess)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onSuccess);

            return TapAwaitedAsync(task, onSuccess);
        }

        /// <summary>
        /// Awaits the result and runs <paramref name="onFailure" /> with the failure if it is a failure.
        /// </summary>
        /// <param name="onFailure">Called with the failure.</param>
        /// <returns>A task that completes with the awaited result.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="onFailure" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<T>> TapFailure(Action<Failure> onFailure)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onFailure);

            return Then(task, onFailure, static (result, action) => result.TapFailure(action));
        }

        /// <summary>
        /// Awaits the result and replaces a failure with the one <paramref name="map" /> returns.
        /// </summary>
        /// <param name="map">Called with the failure to return the new failure. It must not return <see langword="null" />.</param>
        /// <returns>A task that completes with the awaited result, or with the mapped failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="map" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<T>> MapFailure(Func<Failure, Failure> map)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(map);

            return Then(task, map, static (result, function) => result.MapFailure(function));
        }

        /// <summary>
        /// Awaits the result and turns a success into <paramref name="failure" /> if the value doesn't satisfy
        /// <paramref name="predicate" />.
        /// </summary>
        /// <param name="predicate">Called with the success value.</param>
        /// <param name="failure">The failure for a value that doesn't satisfy <paramref name="predicate" />.</param>
        /// <returns>A task that completes with the awaited result, or with <paramref name="failure" />.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" />, <paramref name="predicate" /> or <paramref name="failure" /> is
        /// <see langword="null" />.
        /// </exception>
        public Task<Result<T>> Ensure(Func<T, bool> predicate, Failure failure)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(failure);

            return Then(task, (predicate, failure), static (result, state) => result.Ensure(state.predicate, state.failure));
        }

        /// <summary>
        /// Awaits the result and drops the value, keeping only whether it succeeded.
        /// </summary>
        /// <returns>A task that completes with a success, or with the failure.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="task" /> is <see langword="null" />.</exception>
        public Task<Result> ToResult()
        {
            ArgumentNullException.ThrowIfNull(task);

            return Then(task, 0, static (result, _) => result.ToResult());
        }

        /// <summary>
        /// Awaits the result and returns its value, or <see langword="default" /> for a failure.
        /// </summary>
        /// <returns>A task that completes with the success value, or <see langword="default" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="task" /> is <see langword="null" />.</exception>
        public Task<T?> GetValueOrDefault()
        {
            ArgumentNullException.ThrowIfNull(task);

            return Then(task, 0, static (result, _) => result.GetValueOrDefault());
        }

        /// <summary>
        /// Awaits the result and returns its value, or <paramref name="defaultValue" /> for a failure.
        /// </summary>
        /// <param name="defaultValue">The value for a failure.</param>
        /// <returns>A task that completes with the success value, or <paramref name="defaultValue" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="task" /> is <see langword="null" />.</exception>
        public Task<T> GetValueOrDefault(T defaultValue)
        {
            ArgumentNullException.ThrowIfNull(task);

            return Then(task, defaultValue, static (result, value) => result.GetValueOrDefault(value));
        }

        /// <summary>
        /// Awaits the result and applies an asynchronous step that can pass a cancellation token.
        /// </summary>
        /// <param name="map">Called with the success value and <paramref name="cancellationToken" />.</param>
        /// <param name="cancellationToken">The token to pass to <paramref name="map" />.</param>
        /// <typeparam name="TOut">The type of the mapped value.</typeparam>
        /// <returns>A task that completes with the mapped value, or with the failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="map" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<TOut>> MapAsync<TOut>(
            Func<T, CancellationToken, Task<TOut>> map,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(map);

            return MapAwaitedAsync(task, value => map(value, cancellationToken));
        }

        /// <summary>
        /// Awaits the result and applies an asynchronous step that can pass a cancellation token and returns a result.
        /// </summary>
        /// <param name="bind">Called with the success value and <paramref name="cancellationToken" />.</param>
        /// <param name="cancellationToken">The token to pass to <paramref name="bind" />.</param>
        /// <typeparam name="TOut">The type of the bound value.</typeparam>
        /// <returns>A task that completes with the bound result, or with the failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="bind" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<TOut>> BindAsync<TOut>(
            Func<T, CancellationToken, Task<Result<TOut>>> bind,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bind);

            return BindAwaitedAsync(task, value => bind(value, cancellationToken));
        }
    }

    extension<T>(Result<T> result)
    {
        /// <summary>
        /// Runs <paramref name="onSuccess" /> with the value if the result is a success, and awaits it.
        /// </summary>
        /// <param name="onSuccess">Called with the success value.</param>
        /// <returns>A task that completes with the same result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="onSuccess" /> is <see langword="null" />.</exception>
        public Task<Result<T>> TapAsync(Func<T, Task> onSuccess)
        {
            ArgumentNullException.ThrowIfNull(onSuccess);

            return result.IsSuccess ? TapThenAsync(onSuccess(result.SuccessValue), result) : Task.FromResult(result);
        }

        /// <summary>
        /// Applies an asynchronous step that can pass a cancellation token.
        /// </summary>
        /// <param name="map">Called with the success value and <paramref name="cancellationToken" />.</param>
        /// <param name="cancellationToken">The token to pass to <paramref name="map" />.</param>
        /// <typeparam name="TOut">The type of the mapped value.</typeparam>
        /// <returns>A task that completes with the mapped value, or with the failure.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="map" /> is <see langword="null" />.</exception>
        public Task<Result<TOut>> MapAsync<TOut>(
            Func<T, CancellationToken, Task<TOut>> map,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(map);

            return result.IsSuccess
                ? ToResultAsync(map(result.SuccessValue, cancellationToken))
                : Task.FromResult<Result<TOut>>(result.Failure);
        }

        /// <summary>
        /// Applies an asynchronous step that can pass a cancellation token and returns a result.
        /// </summary>
        /// <param name="bind">Called with the success value and <paramref name="cancellationToken" />.</param>
        /// <param name="cancellationToken">The token to pass to <paramref name="bind" />.</param>
        /// <typeparam name="TOut">The type of the bound value.</typeparam>
        /// <returns>A task that completes with the bound result, or with the failure.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="bind" /> is <see langword="null" />.</exception>
        public Task<Result<TOut>> BindAsync<TOut>(
            Func<T, CancellationToken, Task<Result<TOut>>> bind,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(bind);

            return result.IsSuccess
                ? bind(result.SuccessValue, cancellationToken)
                : Task.FromResult<Result<TOut>>(result.Failure);
        }
    }

    extension<T>(ValueTask<Result<T>> task)
    {
        /// <summary>
        /// Awaits the result and transforms a success value.
        /// </summary>
        /// <param name="map">Called with the success value.</param>
        /// <typeparam name="TOut">The type of the mapped value.</typeparam>
        /// <returns>A task that completes with the mapped value, or with the failure.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="map" /> is <see langword="null" />.</exception>
        public ValueTask<Result<TOut>> Map<TOut>(Func<T, TOut> map)
        {
            ArgumentNullException.ThrowIfNull(map);

            return MapAwaitedAsync(task, map);
        }

        /// <summary>
        /// Awaits the result and chains a step that returns a result.
        /// </summary>
        /// <param name="bind">Called with the success value.</param>
        /// <typeparam name="TOut">The type of the bound value.</typeparam>
        /// <returns>A task that completes with the bound result, or with the failure.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="bind" /> is <see langword="null" />.</exception>
        public ValueTask<Result<TOut>> Bind<TOut>(Func<T, Result<TOut>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);

            return BindAwaitedAsync(task, bind);
        }

        /// <summary>
        /// Awaits the result and turns it into a value.
        /// </summary>
        /// <param name="onSuccess">Called with the success value.</param>
        /// <param name="onFailure">Called with the failure.</param>
        /// <typeparam name="TOut">The type of the value.</typeparam>
        /// <returns>A task that completes with what the matching delegate returns.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="onSuccess" /> or <paramref name="onFailure" /> is <see langword="null" />.
        /// </exception>
        public ValueTask<TOut> Match<TOut>(Func<T, TOut> onSuccess, Func<Failure, TOut> onFailure)
        {
            ArgumentNullException.ThrowIfNull(onSuccess);
            ArgumentNullException.ThrowIfNull(onFailure);

            return MatchAwaitedAsync(task, onSuccess, onFailure);
        }
    }

    extension(Result result)
    {
        /// <summary>
        /// Runs <paramref name="map" /> and returns its value if the result is a success.
        /// </summary>
        /// <param name="map">Called for a success.</param>
        /// <typeparam name="TOut">The type of the value.</typeparam>
        /// <returns>A task that completes with the value, or with the failure.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="map" /> is <see langword="null" />.</exception>
        public Task<Result<TOut>> MapAsync<TOut>(Func<Task<TOut>> map)
        {
            ArgumentNullException.ThrowIfNull(map);

            return result.IsSuccess ? ToResultAsync(map()) : Task.FromResult<Result<TOut>>(result.Failure);
        }

        /// <summary>
        /// Runs <paramref name="bind" /> if the result is a success.
        /// </summary>
        /// <param name="bind">Called for a success.</param>
        /// <returns>A task that completes with the bound result, or with the failure.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="bind" /> is <see langword="null" />.</exception>
        public Task<Result> BindAsync(Func<Task<Result>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);

            return result.IsSuccess ? bind() : Task.FromResult(result);
        }

        /// <summary>
        /// Runs <paramref name="bind" /> if the result is a success.
        /// </summary>
        /// <param name="bind">Called for a success.</param>
        /// <typeparam name="TOut">The type of the bound value.</typeparam>
        /// <returns>A task that completes with the bound result, or with the failure.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="bind" /> is <see langword="null" />.</exception>
        public Task<Result<TOut>> BindAsync<TOut>(Func<Task<Result<TOut>>> bind)
        {
            ArgumentNullException.ThrowIfNull(bind);

            return result.IsSuccess ? bind() : Task.FromResult<Result<TOut>>(result.Failure);
        }

        /// <summary>
        /// Turns the result into a value with an asynchronous step.
        /// </summary>
        /// <param name="onSuccess">Called for a success.</param>
        /// <param name="onFailure">Called with the failure.</param>
        /// <typeparam name="TOut">The type of the value.</typeparam>
        /// <returns>A task that completes with what the matching delegate returns.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="onSuccess" /> or <paramref name="onFailure" /> is <see langword="null" />.
        /// </exception>
        public Task<TOut> MatchAsync<TOut>(Func<Task<TOut>> onSuccess, Func<Failure, Task<TOut>> onFailure)
        {
            ArgumentNullException.ThrowIfNull(onSuccess);
            ArgumentNullException.ThrowIfNull(onFailure);

            return result.IsSuccess ? onSuccess() : onFailure(result.Failure);
        }

        /// <summary>
        /// Runs <paramref name="onSuccess" /> if the result is a success, and awaits it.
        /// </summary>
        /// <param name="onSuccess">Called for a success.</param>
        /// <returns>A task that completes with the same result.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="onSuccess" /> is <see langword="null" />.</exception>
        public Task<Result> TapAsync(Func<Task> onSuccess)
        {
            ArgumentNullException.ThrowIfNull(onSuccess);

            return result.IsSuccess ? TapThenAsync(onSuccess(), result) : Task.FromResult(result);
        }
    }

    extension(Task<Result> task)
    {
        /// <summary>
        /// Awaits the result and returns the value <paramref name="map" /> returns if it is a success.
        /// </summary>
        /// <param name="map">Called for a success.</param>
        /// <typeparam name="TOut">The type of the value.</typeparam>
        /// <returns>A task that completes with the value, or with the failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="map" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<TOut>> Map<TOut>(Func<TOut> map)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(map);

            return Then(task, map, static (result, function) => result.Map(function));
        }

        /// <summary>
        /// Awaits the result and runs <paramref name="bind" /> if it is a success.
        /// </summary>
        /// <param name="bind">Called for a success.</param>
        /// <returns>A task that completes with the bound result, or with the failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="bind" /> is <see langword="null" />.
        /// </exception>
        public Task<Result> Bind(Func<Result> bind)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bind);

            return Then(task, bind, static (result, function) => result.Bind(function));
        }

        /// <summary>
        /// Awaits the result and runs <paramref name="bind" /> if it is a success.
        /// </summary>
        /// <param name="bind">Called for a success.</param>
        /// <typeparam name="TOut">The type of the bound value.</typeparam>
        /// <returns>A task that completes with the bound result, or with the failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="bind" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<TOut>> Bind<TOut>(Func<Result<TOut>> bind)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bind);

            return Then(task, bind, static (result, function) => result.Bind(function));
        }

        /// <summary>
        /// Awaits the result and turns it into a value.
        /// </summary>
        /// <param name="onSuccess">Called for a success.</param>
        /// <param name="onFailure">Called with the failure.</param>
        /// <typeparam name="TOut">The type of the value.</typeparam>
        /// <returns>A task that completes with what the matching delegate returns.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" />, <paramref name="onSuccess" /> or <paramref name="onFailure" /> is
        /// <see langword="null" />.
        /// </exception>
        public Task<TOut> Match<TOut>(Func<TOut> onSuccess, Func<Failure, TOut> onFailure)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onSuccess);
            ArgumentNullException.ThrowIfNull(onFailure);

            return Then(task, (onSuccess, onFailure), static (result, state) => result.Match(state.onSuccess, state.onFailure));
        }

        /// <summary>
        /// Awaits the result and runs <paramref name="onSuccess" /> if it is a success.
        /// </summary>
        /// <param name="onSuccess">Called for a success.</param>
        /// <returns>A task that completes with the awaited result.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="onSuccess" /> is <see langword="null" />.
        /// </exception>
        public Task<Result> Tap(Action onSuccess)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onSuccess);

            return Then(task, onSuccess, static (result, action) => result.Tap(action));
        }

        /// <summary>
        /// Awaits the result and runs <paramref name="onFailure" /> with the failure if it is a failure.
        /// </summary>
        /// <param name="onFailure">Called with the failure.</param>
        /// <returns>A task that completes with the awaited result.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="onFailure" /> is <see langword="null" />.
        /// </exception>
        public Task<Result> TapFailure(Action<Failure> onFailure)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onFailure);

            return Then(task, onFailure, static (result, action) => result.TapFailure(action));
        }

        /// <summary>
        /// Awaits the result and replaces a failure with the one <paramref name="map" /> returns.
        /// </summary>
        /// <param name="map">Called with the failure to return the new failure. It must not return <see langword="null" />.</param>
        /// <returns>A task that completes with the awaited result, or with the mapped failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="map" /> is <see langword="null" />.
        /// </exception>
        public Task<Result> MapFailure(Func<Failure, Failure> map)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(map);

            return Then(task, map, static (result, function) => result.MapFailure(function));
        }

        /// <summary>
        /// Awaits the result and returns the value <paramref name="map" /> returns if it is a success.
        /// </summary>
        /// <param name="map">Called for a success.</param>
        /// <typeparam name="TOut">The type of the value.</typeparam>
        /// <returns>A task that completes with the value, or with the failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="map" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<TOut>> MapAsync<TOut>(Func<Task<TOut>> map)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(map);

            return ThenAsync(task, map, static (result, function) => result.MapAsync(function));
        }

        /// <summary>
        /// Awaits the result and runs <paramref name="bind" /> if it is a success.
        /// </summary>
        /// <param name="bind">Called for a success.</param>
        /// <returns>A task that completes with the bound result, or with the failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="bind" /> is <see langword="null" />.
        /// </exception>
        public Task<Result> BindAsync(Func<Task<Result>> bind)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bind);

            return ThenAsync(task, bind, static (result, function) => result.BindAsync(function));
        }

        /// <summary>
        /// Awaits the result and runs <paramref name="bind" /> if it is a success.
        /// </summary>
        /// <param name="bind">Called for a success.</param>
        /// <typeparam name="TOut">The type of the bound value.</typeparam>
        /// <returns>A task that completes with the bound result, or with the failure.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="bind" /> is <see langword="null" />.
        /// </exception>
        public Task<Result<TOut>> BindAsync<TOut>(Func<Task<Result<TOut>>> bind)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(bind);

            return ThenAsync(task, bind, static (result, function) => result.BindAsync(function));
        }

        /// <summary>
        /// Awaits the result and turns it into a value with an asynchronous step.
        /// </summary>
        /// <param name="onSuccess">Called for a success.</param>
        /// <param name="onFailure">Called with the failure.</param>
        /// <typeparam name="TOut">The type of the value.</typeparam>
        /// <returns>A task that completes with what the matching delegate returns.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" />, <paramref name="onSuccess" /> or <paramref name="onFailure" /> is
        /// <see langword="null" />.
        /// </exception>
        public Task<TOut> MatchAsync<TOut>(Func<Task<TOut>> onSuccess, Func<Failure, Task<TOut>> onFailure)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onSuccess);
            ArgumentNullException.ThrowIfNull(onFailure);

            return ThenAsync(
                task,
                (onSuccess, onFailure),
                static (result, state) => result.MatchAsync(state.onSuccess, state.onFailure));
        }

        /// <summary>
        /// Awaits the result and runs <paramref name="onSuccess" /> if it is a success, then awaits it.
        /// </summary>
        /// <param name="onSuccess">Called for a success.</param>
        /// <returns>A task that completes with the awaited result.</returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="task" /> or <paramref name="onSuccess" /> is <see langword="null" />.
        /// </exception>
        public Task<Result> TapAsync(Func<Task> onSuccess)
        {
            ArgumentNullException.ThrowIfNull(task);
            ArgumentNullException.ThrowIfNull(onSuccess);

            return ThenAsync(task, onSuccess, static (result, function) => result.TapAsync(function));
        }
    }

    // Awaits a task of a result and applies a step to it. The state goes in as an argument so that the step can be a
    // static lambda that captures nothing.
    private static async Task<TOut> Then<TIn, TState, TOut>(
        Task<TIn> task,
        TState state,
        Func<TIn, TState, TOut> step)
    {
        return step(await task.ConfigureAwait(false), state);
    }

    // Like Then, for a step that is itself asynchronous.
    private static async Task<TOut> ThenAsync<TIn, TState, TOut>(
        Task<TIn> task,
        TState state,
        Func<TIn, TState, Task<TOut>> step)
    {
        return await step(await task.ConfigureAwait(false), state).ConfigureAwait(false);
    }

    private static async Task<Result<T>> TapAwaitedAsync<T>(Task<Result<T>> task, Func<T, Task> onSuccess)
    {
        return await (await task.ConfigureAwait(false)).TapAsync(onSuccess).ConfigureAwait(false);
    }

    private static async Task<TResult> TapThenAsync<TResult>(Task tap, TResult result)
    {
        await tap.ConfigureAwait(false);
        return result;
    }

    private static async ValueTask<Result<TOut>> MapAwaitedAsync<T, TOut>(ValueTask<Result<T>> task, Func<T, TOut> map)
    {
        return (await task.ConfigureAwait(false)).Map(map);
    }

    private static async ValueTask<Result<TOut>> BindAwaitedAsync<T, TOut>(
        ValueTask<Result<T>> task,
        Func<T, Result<TOut>> bind)
    {
        return (await task.ConfigureAwait(false)).Bind(bind);
    }

    private static async ValueTask<TOut> MatchAwaitedAsync<T, TOut>(
        ValueTask<Result<T>> task,
        Func<T, TOut> onSuccess,
        Func<Failure, TOut> onFailure)
    {
        return (await task.ConfigureAwait(false)).Match(onSuccess, onFailure);
    }
}