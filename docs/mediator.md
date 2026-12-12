# Cspp.Mediator

A small CQRS toolkit with **no dependencies**: not on other packages, and not on `Cspp.Results`. It follows
[CQRS Pattern the Way It Should've Been From the Start](https://milanjovanovic.tech/blog/cqrs-pattern-the-way-it-should-have-been-from-the-start):
commands and queries are marker interfaces, each has one handler, endpoints inject the handler they need, and
cross-cutting concerns are decorators around handlers. It needs .NET 11.

```sh
dotnet add package Cspp.Mediator
```

## Commands, queries and handlers

```csharp
using Cspp.Mediator;
using Cspp.Results;

public sealed record CompleteTodo(Guid TodoId) : ICommand<Result>;

public sealed record GetTodo(Guid TodoId) : IQuery<Result<TodoDto>>;

internal sealed class CompleteTodoHandler(TodoStore store) : ICommandHandler<CompleteTodo, Result>
{
    public async Task<Result> Handle(CompleteTodo command, CancellationToken cancellationToken)
    {
        Todo? todo = await store.Find(command.TodoId, cancellationToken);
        if (todo is null)
        {
            return new NotFoundFailure("Todo.NotFound", "No such todo.");
        }

        todo.Complete();
        await store.Save(cancellationToken);
        return Result.Success;
    }
}
```

`ICommand<TResponse>` and `IQuery<TResponse>` only mark intent: writes go through commands, reads through queries.
`TResponse` is everything the handler returns, so the package doesn't force a result type on you. The example uses
`Result` and `Result<T>` from Cspp.Results, which makes failures explicit; a plain `int` or a record works as well.

Because the response type is part of the interface, one decorator class covers every command (and one every query),
including commands that return nothing meaningful: there is no separate handler interface for those.

## Using a handler

Inject the handler. There is no mediator in between, and nothing is looked up at run time:

```csharp
app.MapPut("todos/{id:guid}/complete", async (
    Guid id,
    ICommandHandler<CompleteTodo, Result> handler,
    CancellationToken cancellationToken) =>
{
    Result result = await handler.Handle(new CompleteTodo(id), cancellationToken);
    return result.ToHttpResult();   // Cspp.Results.AspNetCore
});
```

When injecting every handler is awkward, register `Sender` and use `ISender`. It resolves the handler from the
`IServiceProvider` and calls it:

```csharp
Result result = await sender.Send(new CompleteTodo(id), cancellationToken);
```

`Sender` caches a small invoker for each command and query type and creates it with `MakeGenericType`, so code that is
trimmed or compiled ahead of time should inject handlers instead.

## Decorators

Derive from `CommandHandlerDecorator<TCommand, TResponse>` or `QueryHandlerDecorator<TQuery, TResponse>`, and override
`Handle` to add behavior around `Inner`:

```csharp
internal sealed class LoggingDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> inner,
    ILogger<TCommand> logger)
    : CommandHandlerDecorator<TCommand, TResponse>(inner)
    where TCommand : ICommand<TResponse>
{
    public override async Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken)
    {
        logger.LogInformation("Processing {Command}", typeof(TCommand).Name);
        TResponse response = await base.Handle(command, cancellationToken);
        logger.LogInformation("Completed {Command}", typeof(TCommand).Name);
        return response;
    }
}
```

A decorator that doesn't call `base.Handle` stops the request there, for example to return a validation failure.

`DecorateWith` wraps a handler in code. Each call wraps what is already there, so **the decorator applied last is the
outermost and runs first**, as in the article:

```csharp
ICommandHandler<CompleteTodo, Result> handler = new CompleteTodoHandler(store)
    .DecorateWith(inner => new ValidationDecorator<CompleteTodo, Result>(inner, validators))
    .DecorateWith(inner => new LoggingDecorator<CompleteTodo, Result>(inner, logger));
// logging, then validation, then the handler: logging sees a validation failure too
```

## Registering handlers

The package doesn't depend on a container, so `HandlerDiscovery.FindHandlers` returns what to register and you register
it with yours. With `Microsoft.Extensions.DependencyInjection`:

```csharp
foreach (HandlerRegistration handler in HandlerDiscovery.FindHandlers(typeof(Program).Assembly))
{
    services.AddScoped(handler.Service, handler.Implementation);
}

services.AddScoped<ISender, Sender>();   // only if you use ISender
```

It finds concrete classes, internal ones included, and skips abstract and open generic classes. To decorate, register the
implementation as itself and build the decorated chain in a factory:

```csharp
services.AddScoped<CompleteTodoHandler>();
services.AddScoped<ICommandHandler<CompleteTodo, Result>>(provider => provider
    .GetRequiredService<CompleteTodoHandler>()
    .DecorateWith(inner => ActivatorUtilities.CreateInstance<LoggingDecorator<CompleteTodo, Result>>(provider, inner)));
```
