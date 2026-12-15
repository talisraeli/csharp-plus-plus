using System.Net.Mime;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;

namespace Cspp.Results.AspNetCore;

/// <summary>
/// A response an endpoint can produce, for OpenAPI.
/// </summary>
internal sealed class ResultResponseMetadata : IProducesResponseTypeMetadata
{
    private static readonly int[] ProblemStatuses =
    [
        StatusCodes.Status400BadRequest,
        StatusCodes.Status401Unauthorized,
        StatusCodes.Status404NotFound,
        StatusCodes.Status409Conflict,
        StatusCodes.Status500InternalServerError,
    ];

    internal ResultResponseMetadata(int statusCode, Type? type, IEnumerable<string> contentTypes)
    {
        StatusCode = statusCode;
        Type = type;
        ContentTypes = contentTypes;
    }

    public Type? Type { get; }

    public int StatusCode { get; }

    public IEnumerable<string> ContentTypes { get; }

    internal static void AddProblems(IList<object> metadata)
    {
        foreach (int status in ProblemStatuses)
        {
            Type type = status == StatusCodes.Status400BadRequest ? typeof(HttpValidationProblemDetails) : typeof(ProblemDetails);
            metadata.Add(new ResultResponseMetadata(status, type, ["application/problem+json"]));
        }
    }
}