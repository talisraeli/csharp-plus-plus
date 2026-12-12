using Microsoft.AspNetCore.Http;

namespace Cspp.Results.AspNetCore;

/// <summary>
/// Turns a <see cref="Failure" /> into a problem details response.
/// </summary>
internal static class FailureProblem
{
    private const string UnexpectedError = "An unexpected error occurred.";

    internal static int StatusOf(Failure failure)
    {
        return failure switch
        {
            NotFoundFailure => StatusCodes.Status404NotFound,
            ConflictFailure => StatusCodes.Status409Conflict,
            UnauthorizedFailure => StatusCodes.Status401Unauthorized,
            ValidationFailure => StatusCodes.Status400BadRequest,
            AggregateFailure aggregate => StatusOf(aggregate.Failures[0]),
            _ => StatusCodes.Status500InternalServerError,
        };
    }

    internal static IResult ToProblem(Failure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);

        if (failure is ValidationFailure validation)
        {
            return TypedResults.ValidationProblem(
                ToErrors([validation]),
                validation.Error,
                extensions: Code(validation.Code));
        }

        if (failure is AggregateFailure aggregate)
        {
            return AggregateToProblem(aggregate);
        }

        return TypedResults.Problem(
            DetailOf(failure),
            statusCode: StatusOf(failure),
            extensions: Code(failure.Code));
    }

    // A failure's message is for people who call the API, except an exception's (the code of Result.Try's failure): that
    // can name types, paths or queries.
    private static string DetailOf(Failure failure)
    {
        return failure.Code == Failure.Exception.Code ? UnexpectedError : failure.Error;
    }

    private static IResult AggregateToProblem(AggregateFailure aggregate)
    {
        if (aggregate.Failures.All(failure => failure is ValidationFailure))
        {
            return TypedResults.ValidationProblem(
                ToErrors(aggregate.Failures.Cast<ValidationFailure>()),
                aggregate.Error,
                extensions: Code(aggregate.Code));
        }

        Dictionary<string, object?> extensions = Code(aggregate.Code);
        extensions["failures"] = aggregate.Failures
            .Select(failure => new { code = failure.Code, error = DetailOf(failure) })
            .ToArray();

        return TypedResults.Problem(aggregate.Error, statusCode: StatusOf(aggregate), extensions: extensions);
    }

    // The fields of several validation failures in one dictionary; a field that appears twice has its messages joined.
    private static Dictionary<string, string[]> ToErrors(IEnumerable<ValidationFailure> failures)
    {
        return failures
            .SelectMany(failure => failure.Errors)
            .GroupBy(field => field.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.SelectMany(field => field.Value).ToArray(), StringComparer.Ordinal);
    }

    private static Dictionary<string, object?> Code(string code)
    {
        return new Dictionary<string, object?> { ["code"] = code };
    }
}