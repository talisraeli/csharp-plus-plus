using System.Net.Mime;
using System.Reflection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace Cspp.Results.AspNetCore;

/// <summary>
/// The HTTP response for a <see cref="Result{T}" />: <c>200 OK</c> with the value as JSON for a success, or a problem
/// details response for a failure. Get it from <see cref="ResultHttpExtensions.ToHttpResult{T}(Result{T})" />.
/// </summary>
/// <remarks>
/// A minimal API handler that declares this type as its return type also tells OpenAPI which responses it can
/// produce: <c>200</c> with a <typeparamref name="T" /> and the problem responses <c>400</c>, <c>401</c>, <c>404</c>,
/// <c>409</c> and <c>500</c>.
/// </remarks>
/// <typeparam name="T">The type of the success value.</typeparam>
public sealed class ResultHttpResult<T> : IResult, IEndpointMetadataProvider
{
    private readonly Result<T> result;
    private readonly Func<T, IResult>? onSuccess;

    internal ResultHttpResult(Result<T> result, Func<T, IResult>? onSuccess)
    {
        this.result = result;
        this.onSuccess = onSuccess;
    }

    /// <summary>
    /// Adds the responses this result can produce to the endpoint's metadata.
    /// </summary>
    /// <param name="method">The handler method.</param>
    /// <param name="builder">The builder of the endpoint.</param>
    public static void PopulateMetadata(MethodInfo method, EndpointBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Metadata.Add(
            new ResultResponseMetadata(StatusCodes.Status200OK, typeof(T), [MediaTypeNames.Application.Json]));
        ResultResponseMetadata.AddProblems(builder.Metadata);
    }

    /// <inheritdoc />
    public Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        IResult response;
        if (result.TryGetValue(out Failure? failure))
        {
            response = FailureProblem.ToProblem(failure);
        }
        else
        {
            T value = result.GetValueOrDefault()!;
            response = onSuccess is null ? TypedResults.Ok(value) : onSuccess(value);
        }

        return response.ExecuteAsync(httpContext);
    }
}