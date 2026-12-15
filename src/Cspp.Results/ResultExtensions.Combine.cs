using System.Collections.ObjectModel;

namespace Cspp.Results;

/// <content>
/// <c>Result.Combine</c> and <c>Result.CombineAll</c>, which turn several results into one.
/// </content>
public static partial class ResultExtensions
{
    extension(Result)
    {
        /// <summary>
        /// Combines several results into one: a success if every result is a success, or the first failure.
        /// </summary>
        /// <param name="results">The results to combine. Reading stops at the first failure.</param>
        /// <returns>A success, or the first failure in <paramref name="results" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="results" /> is <see langword="null" />.</exception>
        public static Result Combine(params IEnumerable<Result> results)
        {
            ArgumentNullException.ThrowIfNull(results);

            foreach (Result result in results)
            {
                if (result.IsFailure)
                {
                    return result;
                }
            }

            return Result.Success;
        }

        /// <summary>
        /// Combines several results into one: a success holding every value, or the first failure.
        /// </summary>
        /// <param name="results">The results to combine. Reading stops at the first failure.</param>
        /// <typeparam name="T">The type of the success values.</typeparam>
        /// <returns>A success holding the values in order, or the first failure in <paramref name="results" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="results" /> is <see langword="null" />.</exception>
        public static Result<IReadOnlyList<T>> Combine<T>(params IEnumerable<Result<T>> results)
        {
            ArgumentNullException.ThrowIfNull(results);

            List<T> values = NewList<T>(results);
            foreach (Result<T> result in results)
            {
                if (result.IsFailure)
                {
                    return result.Failure;
                }

                values.Add(result.SuccessValue);
            }

            return values.AsReadOnly();
        }

        /// <summary>
        /// Combines several results into one, reporting every failure: a success if every result is a success, the
        /// failure if exactly one result fails, or an <see cref="AggregateFailure" /> holding every failure in order. An
        /// <see cref="AggregateFailure" /> among the failures is flattened into it.
        /// </summary>
        /// <param name="results">The results to combine. Every result is read.</param>
        /// <returns>A success, the single failure, or an <see cref="AggregateFailure" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="results" /> is <see langword="null" />.</exception>
        public static Result CombineAll(params IEnumerable<Result> results)
        {
            ArgumentNullException.ThrowIfNull(results);

            List<Failure> failures = [];
            foreach (Result result in results)
            {
                if (result.IsFailure)
                {
                    failures.Add(result.Failure);
                }
            }

            return failures.Count == 0 ? Result.Success : OneOrAggregate(failures);
        }

        /// <summary>
        /// Combines several results into one, reporting every failure: a success holding every value if every result is
        /// a success, the failure if exactly one result fails, or an <see cref="AggregateFailure" /> holding every
        /// failure in order. An <see cref="AggregateFailure" /> among the failures is flattened into it.
        /// </summary>
        /// <param name="results">The results to combine. Every result is read.</param>
        /// <typeparam name="T">The type of the success values.</typeparam>
        /// <returns>A success holding the values in order, the single failure, or an <see cref="AggregateFailure" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="results" /> is <see langword="null" />.</exception>
        public static Result<IReadOnlyList<T>> CombineAll<T>(params IEnumerable<Result<T>> results)
        {
            ArgumentNullException.ThrowIfNull(results);

            List<T> values = NewList<T>(results);
            List<Failure> failures = [];
            foreach (Result<T> result in results)
            {
                if (result.IsFailure)
                {
                    failures.Add(result.Failure);
                }
                else if (failures.Count == 0)
                {
                    // Once a result fails, the values are never returned, so stop collecting them.
                    values.Add(result.SuccessValue);
                }
            }

            return failures.Count == 0 ? values.AsReadOnly() : OneOrAggregate(failures);
        }

        /// <summary>
        /// Combines several results into one: a success if every result is a success, or the first failure. This
        /// overload takes the results as arguments or a span, and does not allocate.
        /// </summary>
        /// <param name="results">The results to combine. Reading stops at the first failure.</param>
        /// <returns>A success, or the first failure in <paramref name="results" />.</returns>
        public static Result Combine(params ReadOnlySpan<Result> results)
        {
            foreach (Result result in results)
            {
                if (result.IsFailure)
                {
                    return result;
                }
            }

            return Result.Success;
        }

        /// <summary>
        /// Combines several results into one: a success holding every value, or the first failure. This overload takes
        /// the results as arguments or a span, and allocates only the list of values, once every result is a success.
        /// </summary>
        /// <param name="results">The results to combine. Reading stops at the first failure.</param>
        /// <typeparam name="T">The type of the success values.</typeparam>
        /// <returns>A success holding the values in order, or the first failure in <paramref name="results" />.</returns>
        public static Result<IReadOnlyList<T>> Combine<T>(params ReadOnlySpan<Result<T>> results)
        {
            foreach (Result<T> result in results)
            {
                if (result.IsFailure)
                {
                    return result.Failure;
                }
            }

            return ValuesOf(results);
        }

        /// <summary>
        /// Combines several results into one, reporting every failure: a success if every result is a success, the
        /// failure if exactly one result fails, or an <see cref="AggregateFailure" /> holding every failure in order.
        /// This overload takes the results as arguments or a span, and allocates only when more than one result fails.
        /// </summary>
        /// <param name="results">The results to combine. Every result is read.</param>
        /// <returns>A success, the single failure, or an <see cref="AggregateFailure" />.</returns>
        public static Result CombineAll(params ReadOnlySpan<Result> results)
        {
            int failureCount = 0;
            foreach (Result result in results)
            {
                if (result.IsFailure)
                {
                    failureCount++;
                }
            }

            if (failureCount == 0)
            {
                return Result.Success;
            }

            // A single failure is returned as it is, so only several failures allocate.
            List<Failure>? failures = failureCount > 1 ? new(failureCount) : null;
            foreach (Result result in results)
            {
                if (result.IsFailure)
                {
                    if (failures is null)
                    {
                        return result;
                    }

                    failures.Add(result.Failure);
                }
            }

            return OneOrAggregate(failures!);
        }

        /// <summary>
        /// Combines several results into one, reporting every failure: a success holding every value if every result is
        /// a success, the failure if exactly one result fails, or an <see cref="AggregateFailure" /> holding every
        /// failure in order. This overload takes the results as arguments or a span, and allocates only the list of
        /// values when every result is a success, or the <see cref="AggregateFailure" /> when several results fail.
        /// </summary>
        /// <param name="results">The results to combine. Every result is read.</param>
        /// <typeparam name="T">The type of the success values.</typeparam>
        /// <returns>A success holding the values in order, the single failure, or an <see cref="AggregateFailure" />.</returns>
        public static Result<IReadOnlyList<T>> CombineAll<T>(params ReadOnlySpan<Result<T>> results)
        {
            int failureCount = 0;
            foreach (Result<T> result in results)
            {
                if (result.IsFailure)
                {
                    failureCount++;
                }
            }

            if (failureCount == 0)
            {
                return ValuesOf(results);
            }

            // A single failure is returned as it is, so only several failures allocate.
            List<Failure>? failures = failureCount > 1 ? new(failureCount) : null;
            foreach (Result<T> result in results)
            {
                if (result.IsFailure)
                {
                    if (failures is null)
                    {
                        return result.Failure;
                    }

                    failures.Add(result.Failure);
                }
            }

            return OneOrAggregate(failures!);
        }
    }

    // The success values of results that are all successes, in a read-only list of exactly their count.
    private static ReadOnlyCollection<T> ValuesOf<T>(ReadOnlySpan<Result<T>> results)
    {
        if (results.IsEmpty)
        {
            return ReadOnlyCollection<T>.Empty;
        }

        T[] values = new T[results.Length];
        for (int i = 0; i < results.Length; i++)
        {
            values[i] = results[i].SuccessValue;
        }

        return Array.AsReadOnly(values);
    }

    // The failure for one or more collected failures: the failure itself, or an AggregateFailure of all of them. An
    // AggregateFailure among them is replaced by the failures it holds, so the aggregate never nests.
    private static Failure OneOrAggregate(List<Failure> failures)
    {
        List<Failure> flat = [with(capacity: failures.Count)];
        foreach (Failure failure in failures)
        {
            if (failure is AggregateFailure aggregate)
            {
                flat.AddRange(aggregate.Failures);
            }
            else
            {
                flat.Add(failure);
            }
        }

        return flat.Count == 1 ? flat[0] : new AggregateFailure(flat);
    }

    // An empty list with room for the results when their count is known without enumerating them.
    private static List<T> NewList<T>(IEnumerable<Result<T>> results)
    {
        return results.TryGetNonEnumeratedCount(out int count) ? [with(capacity: count)] : [];
    }
}