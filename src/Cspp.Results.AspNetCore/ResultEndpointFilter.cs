using System.Runtime.CompilerServices;

using Microsoft.AspNetCore.Http;

namespace Cspp.Results.AspNetCore;

/// <summary>
/// An endpoint filter that turns a <see cref="Result" /> or a <see cref="Result{T}" /> a handler returns into a
/// response, as <see cref="ResultHttpExtensions" /> does. Add it with <c>WithResultMapping</c>.
/// </summary>
/// <remarks>
/// A handler that returns something else is left alone. OpenAPI can't see what the handler returns through the filter,
/// so declare the responses, or return <see cref="ResultHttpResult{T}" /> from <c>ToHttpResult</c> instead.
/// </remarks>
public sealed class ResultEndpointFilter : IEndpointFilter
{
    /// <inheritdoc />
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        object? returned = await next(context).ConfigureAwait(false);

        return returned switch
        {
            Result result => result.ToHttpResult(),
            IUnion union when IsResultOfT(union.GetType()) => union.Value is Failure failure
                ? FailureProblem.ToProblem(failure)
                : TypedResults.Ok(union.Value),
            _ => returned,
        };
    }

    private static bool IsResultOfT(Type type)
    {
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Result<>);
    }
}