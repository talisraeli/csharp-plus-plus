using Microsoft.AspNetCore.Http;

namespace Cspp.Results.AspNetCore;

/// <summary>
/// Members that turn a <see cref="Result" /> or a <see cref="Result{T}" /> into a minimal API response.
/// </summary>
/// <remarks>
/// A failure becomes a problem details response whose status follows its kind: <see cref="NotFoundFailure" /> 404,
/// <see cref="ConflictFailure" /> 409, <see cref="UnauthorizedFailure" /> 401, <see cref="ValidationFailure" /> 400
/// with its fields in <c>errors</c>, and any other failure, including one <c>Result.Try</c> returns for an exception, 500. An
/// <see cref="AggregateFailure" /> of validation failures is one validation problem; any other aggregate uses the status
/// of its first failure and lists every failure in <c>failures</c>. The problem has the failure's code in <c>code</c>.
/// The message of a failure with the code <c>Failure.Exception</c>, which <c>Result.Try</c> returns for an exception, is never sent.
/// </remarks>
public static class ResultHttpExtensions
{
    extension(Result result)
    {
        /// <summary>
        /// Turns the result into a response: <c>204 No Content</c> for a success, or a problem details response.
        /// </summary>
        /// <returns>The response. Declare it as the handler's return type to describe the responses in OpenAPI.</returns>
        public ResultHttpResult ToHttpResult()
        {
            return new ResultHttpResult(result);
        }
    }

    extension<T>(Result<T> result)
    {
        /// <summary>
        /// Turns the result into a response: <c>200 OK</c> with the value as JSON for a success, or a problem details
        /// response.
        /// </summary>
        /// <returns>The response. Declare it as the handler's return type to describe the responses in OpenAPI.</returns>
        public ResultHttpResult<T> ToHttpResult()
        {
            return new ResultHttpResult<T>(result, null);
        }

        /// <summary>
        /// Turns the result into a response, using <paramref name="onSuccess" /> for a success, such as
        /// <c>TypedResults.Created</c>, and a problem details response for a failure.
        /// </summary>
        /// <param name="onSuccess">Called with the value to return the response for a success.</param>
        /// <returns>The response. OpenAPI describes it as <c>200</c> with a <typeparamref name="T" />.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="onSuccess" /> is <see langword="null" />.</exception>
        public ResultHttpResult<T> ToHttpResult(Func<T, IResult> onSuccess)
        {
            ArgumentNullException.ThrowIfNull(onSuccess);

            return new ResultHttpResult<T>(result, onSuccess);
        }
    }
}