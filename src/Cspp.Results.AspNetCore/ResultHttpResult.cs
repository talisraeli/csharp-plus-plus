using System.Net.Mime;
using System.Reflection;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace Cspp.Results.AspNetCore;

/// <summary>
/// The HTTP response for a <see cref="Result" />: <c>204 No Content</c> for a success, or a problem details response
/// for a failure. Get it from <see cref="ResultHttpExtensions.ToHttpResult(Result)" />.
/// </summary>
/// <remarks>
/// A minimal API handler that declares this type as its return type also tells OpenAPI which responses it can
/// produce: <c>204</c> and the problem responses <c>400</c>, <c>401</c>, <c>404</c>, <c>409</c> and <c>500</c>.
/// </remarks>
public sealed class ResultHttpResult : IResult, IEndpointMetadataProvider
{
    private readonly Result result;

    internal ResultHttpResult(Result result)
    {
        this.result = result;
    }

    /// <summary>
    /// Adds the responses this result can produce to the endpoint's metadata.
    /// </summary>
    /// <param name="method">The handler method.</param>
    /// <param name="builder">The builder of the endpoint.</param>
    public static void PopulateMetadata(MethodInfo method, EndpointBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Metadata.Add(new ResultResponseMetadata(StatusCodes.Status204NoContent, null, []));
        ResultResponseMetadata.AddProblems(builder.Metadata);
    }

    /// <inheritdoc />
    public Task ExecuteAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);

        IResult response = result.TryGetValue(out Failure? failure)
            ? FailureProblem.ToProblem(failure)
            : TypedResults.NoContent();

        return response.ExecuteAsync(httpContext);
    }
}