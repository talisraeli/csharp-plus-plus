# Cspp.Results.AspNetCore

Turns results into minimal API responses. It needs .NET 11 and references the ASP.NET Core shared framework.

```sh
dotnet add package Cspp.Results.AspNetCore
```

## Returning a result

`ToHttpResult()` turns a `Result<T>` into `200 OK` with the value as JSON, or a problem details response for a failure.
For the non-generic `Result` a success is `204 No Content`.

```csharp
using Cspp.Results;
using Cspp.Results.AspNetCore;

app.MapGet("/users/{id}", (int id, Users users) => users.Find(id).ToHttpResult());

app.MapPost("/users", (NewUser user, Users users) =>
    users.Create(user).ToHttpResult(created => TypedResults.Created($"/users/{created.Id}", created)));
```

A handler that returns `ResultHttpResult<T>` (the type `ToHttpResult()` returns) also describes its responses to
OpenAPI 3.2: `200` with a `T`, and the problem responses `400` (`HttpValidationProblemDetails`), `401`, `404`, `409` and
`500` (`ProblemDetails`). A lambda whose return type is `IResult` or `object` has no such metadata, so keep the declared
return type.

## How failures map

| Failure                                  | Status | Notes                                                              |
|------------------------------------------|--------|--------------------------------------------------------------------|
| `NotFoundFailure`                        | 404    |                                                                    |
| `ConflictFailure`                        | 409    |                                                                    |
| `UnauthorizedFailure`                    | 401    |                                                                    |
| `ValidationFailure`                      | 400    | The fields are in `errors`, as for `TypedResults.ValidationProblem`. |
| `AggregateFailure` of validation failures | 400    | The fields of every failure, with messages for a repeated field joined. |
| Any other `AggregateFailure`             | status of its first failure | Every failure is listed in `failures`.              |
| Any other `Failure`                      | 500    | `Error` is the `detail`.                                           |

Every problem has the failure's code in `code`. The message of the failure `Result.Try` returns for an exception is never
sent: the `detail` is `An unexpected error occurred.`.

## Mapping every endpoint

`WithResultMapping()` adds an endpoint filter that maps a `Result` or `Result<T>` a handler returns, so handlers can
return results directly. Call it on a route group to cover every endpoint in it:

```csharp
RouteGroupBuilder users = app.MapGroup("/users").WithResultMapping();
users.MapGet("/{id}", (int id, Users all) => all.Find(id));   // returns Result<User>
```

A handler that returns anything else is left alone. The filter can't tell OpenAPI what the handler returns; use
`ToHttpResult()` when the documentation matters.
