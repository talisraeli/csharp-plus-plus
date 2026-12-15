namespace Cspp.Results;

/// <content>
/// Recovering from a failure, taking a value out of a result, matching with actions, creating a result from a
/// nullable value, flattening and zipping.
/// </content>
public static partial class ResultExtensions
{
    extension(Result)
    {
        /// <summary>
        /// Creates a result from a nullable reference: a success holding <paramref name="value" />, or
        /// <paramref name="ifNull" /> if it is <see langword="null" />.
        /// </summary>
        /// <param name="value">The value, or <see langword="null" />.</param>
        /// <param name="ifNull">The failure to return for <see langword="null" />. Cannot be <see langword="null" />.</param>
        /// <typeparam name="T">The type of the value. It must not be a <see cref="Failure" /> (<c>CSPP0001</c>).</typeparam>
        /// <returns>A success holding the value, or <paramref name="ifNull" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="ifNull" /> is <see langword="null" />.</exception>
        public static Result<T> From<T>(T? value, Failure ifNull)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(ifNull);

            return value is null ? ifNull : value;
        }

        /// <summary>
        /// Creates a result from a nullable value: a success holding the value, or <paramref name="ifNull" /> if it has
        /// none.
        /// </summary>
        /// <param name="value">The value, or <see langword="null" />.</param>
        /// <param name="ifNull">The failure to return for <see langword="null" />. Cannot be <see langword="null" />.</param>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <returns>A success holding the value, or <paramref name="ifNull" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="ifNull" /> is <see langword="null" />.</exception>
        public static Result<T> From<T>(T? value, Failure ifNull)
            where T : struct
        {
            ArgumentNullException.ThrowIfNull(ifNull);

            return value.HasValue ? value.Value : ifNull;
        }
    }

    extension<T>(Result<T> result)
    {
        /// <summary>
        /// Replaces a failure with a success holding <paramref name="value" />.
        /// </summary>
        /// <param name="value">The value for a failure.</param>
        /// <returns>The result itself if it is a success, otherwise a success holding <paramref name="value" />.</returns>
        public Result<T> Recover(T value)
        {
            return result.IsSuccess ? result : value;
        }

        /// <summary>
        /// Replaces a failure with a success holding the value <paramref name="recover" /> returns.
        /// </summary>
        /// <param name="recover">Called with the failure to return the value. Not called for a success.</param>
        /// <returns>The result itself if it is a success, otherwise a success holding the recovered value.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="recover" /> is <see langword="null" />.</exception>
        public Result<T> Recover(Func<Failure, T> recover)
        {
            ArgumentNullException.ThrowIfNull(recover);

            return result.IsSuccess ? result : recover(result.Failure);
        }

        /// <summary>
        /// Replaces a failure with another result, for example a fallback source.
        /// </summary>
        /// <param name="fallback">Called with the failure to return the other result. Not called for a success.</param>
        /// <returns>The result itself if it is a success, otherwise the result <paramref name="fallback" /> returns.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="fallback" /> is <see langword="null" />.</exception>
        public Result<T> OrElse(Func<Failure, Result<T>> fallback)
        {
            ArgumentNullException.ThrowIfNull(fallback);

            return result.IsSuccess ? result : fallback(result.Failure);
        }

        /// <summary>
        /// Gets the success value, or throws if the result is a failure.
        /// </summary>
        /// <returns>The success value, which may be <see langword="null" /> when <typeparamref name="T" /> allows it.</returns>
        /// <exception cref="FailureException">The result is a failure; <see cref="FailureException.Failure" /> holds it.</exception>
        public T GetValueOrThrow()
        {
            return result.IsSuccess ? result.SuccessValue : throw new FailureException(result.Failure);
        }

        /// <summary>
        /// Runs <paramref name="onSuccess" /> with the value for a success, or <paramref name="onFailure" /> with the
        /// failure for a failure.
        /// </summary>
        /// <param name="onSuccess">Called with the success value.</param>
        /// <param name="onFailure">Called with the failure.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="onSuccess" /> or <paramref name="onFailure" /> is <see langword="null" />.
        /// </exception>
        public void Match(Action<T> onSuccess, Action<Failure> onFailure)
        {
            ArgumentNullException.ThrowIfNull(onSuccess);
            ArgumentNullException.ThrowIfNull(onFailure);

            if (result.IsSuccess)
            {
                onSuccess(result.SuccessValue);
            }
            else
            {
                onFailure(result.Failure);
            }
        }

        /// <summary>
        /// Combines this result with <paramref name="other" /> into a result holding both values.
        /// </summary>
        /// <param name="other">The result to combine with.</param>
        /// <typeparam name="TOther">The type of the other success value.</typeparam>
        /// <returns>
        /// A success holding both values, otherwise the failure of this result, or, if it is a success, that of
        /// <paramref name="other" />. Use <c>Result.CombineAll</c> to report every failure.
        /// </returns>
        public Result<(T First, TOther Second)> Zip<TOther>(Result<TOther> other)
        {
            if (result.IsFailure)
            {
                return result.Failure;
            }

            return other.IsSuccess ? (result.SuccessValue, other.SuccessValue) : other.Failure;
        }
    }

    extension<T>(Result<Result<T>> result)
    {
        /// <summary>
        /// Turns a result holding a result into a single result.
        /// </summary>
        /// <returns>The inner result for a success, otherwise the failure.</returns>
        public Result<T> Flatten()
        {
            return result.IsSuccess ? result.SuccessValue : result.Failure;
        }
    }

    extension(Result result)
    {
        /// <summary>
        /// Runs <paramref name="onSuccess" /> for a success, or <paramref name="onFailure" /> with the failure for a
        /// failure.
        /// </summary>
        /// <param name="onSuccess">Called for a success.</param>
        /// <param name="onFailure">Called with the failure.</param>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="onSuccess" /> or <paramref name="onFailure" /> is <see langword="null" />.
        /// </exception>
        public void Match(Action onSuccess, Action<Failure> onFailure)
        {
            ArgumentNullException.ThrowIfNull(onSuccess);
            ArgumentNullException.ThrowIfNull(onFailure);

            if (result.IsSuccess)
            {
                onSuccess();
            }
            else
            {
                onFailure(result.Failure);
            }
        }

        /// <summary>
        /// Throws if the result is a failure.
        /// </summary>
        /// <exception cref="FailureException">The result is a failure; <see cref="FailureException.Failure" /> holds it.</exception>
        public void ThrowIfFailure()
        {
            if (result.IsFailure)
            {
                throw new FailureException(result.Failure);
            }
        }
    }
}