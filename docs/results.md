# Cspp.Results

A `Result` type for returning success or failure without throwing exceptions. It is built on C# union types (`[Union]` /
`IUnion`).

| Type               | Description                                                                                                                                |
|--------------------|--------------------------------------------------------------------------------------------------------------------------------------------|
| `Result`           | A union of `Success` or `Failure`.                                                                                                         |
| `Result<T>`        | A union of a `T` value or `Failure`.                                                                                                       |
| `Success`          | A singleton, obtained through `Result.Success`, marking success for the non-generic `Result`.                                              |
| `Failure`          | A `Code` and an `Error` message, neither null nor whitespace. Predefined: `Failure.Unknown`, `Failure.Uninitialized`, `Failure.Exception`. |
| `NotFoundFailure`, `ConflictFailure`, `UnauthorizedFailure` | Failures that say what kind of problem it was, so code can tell a missing record from a duplicate or a refused caller. |
| `ValidationFailure` | A failure with the messages for each field that failed, in `Errors`.                                                                       |
| `ExceptionFailure` | A `Failure` with the code `Failure.Exception` that keeps the thrown exception in `Cause`. `Result.Try` returns it.                       |
| `AggregateFailure` | A `Failure` holding several failures in `Failures`, with the code `Failure.Multiple`. `Result.CombineAll` returns it.                      |

## Creating and matching results

```csharp
using Cspp.Results;

Result<int> Parse(string text) =>
    int.TryParse(text, out int value)
        ? value
        : new Failure("Parse.Invalid", $"'{text}' is not a number.");

string message = Parse("42") switch
{
    int value => $"Parsed {value}",
    Failure failure => $"{failure.Code}: {failure.Error}",
};
```

A value or a `Failure` converts to `Result<T>` implicitly, and union pattern matching works on the case directly, so no
wrapping or casting is needed. Because the union's cases are known, the switch is exhaustive without a discard (`_`)
arm. If you only need to check which case you have, `result.IsSuccess` and `result.IsFailure` are also available, and
`TryGetValue` gives you the case without pattern matching.

In logs, test failures and the debugger, a result shows as `Success(42)`, `Success(null)`, `Success` for the
non-generic `Result`, or `Failure(Parse.Invalid: 'x' is not a number.)`. A `Failure` on its own shows as
`Parse.Invalid: 'x' is not a number.`, and an `AggregateFailure` lists every failure it holds.

## Chaining steps

To transform a result or chain steps that can fail without a `switch` at each step, use `Map`, `Bind`, `Match` and
`GetValueOrDefault`:

```csharp
Result<Order> order = Parse(text)
    .Bind(FindCustomer)                     // Result<Customer> FindCustomer(int id)
    .Map(customer => new Order(customer));  // a failure from Parse or FindCustomer passes through

string summary = order.Match(o => $"Order for {o.Customer.Name}", failure => failure.Error);
int quantity = Parse(text).GetValueOrDefault(1);
```

`Map` is for steps that always succeed, and `Bind` is for steps that return a `Result<T>` of their own. On a failure,
neither calls its delegate. `GetValueOrDefault()` without a default value returns `default(T)` on a failure.

To fail from inside a step, use `Bind` and return the failure. Returning a `Failure` from `Map` is a compile error; see
[Analyzers](analyzers.md).

## Query syntax

When a later step needs values from several earlier ones, nested `Bind` calls get deep. C# query syntax flattens them:

```csharp
Result<Order> order =
    from id in Parse(text)
    from customer in FindCustomer(id)  // Result<Customer> FindCustomer(int id)
    from product in FindProduct(sku)   // Result<Product> FindProduct(string sku)
    select new Order(customer, product);
```

Each `from` is a step that can fail, and the first failure ends the query. `let` works too. There is no `where`: a
condition that doesn't hold has no failure to report, so use `Ensure` instead.

## Validating and combining results

To check a condition on the success value, use `Ensure`. A success that fails the check becomes the failure you pass, or
the one a delegate builds from the value; a failure passes through without checking:

```csharp
Result<Order> order = Parse(text)
    .Ensure(o => o.Quantity > 0, new Failure("Order.Quantity", "Quantity must be positive."))
    .Ensure(o => o.Total <= limit, o => new Failure("Order.Limit", $"{o.Total} is over the limit."));
```

To turn several results into one, use `Result.Combine`, which stops at the first failure, or `Result.CombineAll`, which
reports every failure. Both take any number of results, or a collection:

```csharp
Result valid = Result.Combine(ValidateName(name), ValidateEmail(email));        // success, or the first failure
Result<IReadOnlyList<int>> ids = Result.Combine(texts.Select(Parse));           // every value, or the first failure

Result checkedAll = Result.CombineAll(ValidateName(name), ValidateEmail(email));
string message = checkedAll switch
{
    Success => "Valid.",
    AggregateFailure all => string.Join(" ", all.Failures.Select(f => f.Error)), // several failures
    Failure one => one.Error,                                                    // exactly one failure
};
```

`CombineAll` returns a single failure unchanged, and an `AggregateFailure` only when more than one failure results. An
`AggregateFailure` among the failures is flattened into the new one, so aggregates never nest. Two aggregate failures
are equal when they hold equal failures in the same order.

Results passed as arguments, or as a span, go to overloads that take a `ReadOnlySpan`. These don't allocate unless they
return the list of values or an `AggregateFailure`, so `Result.Combine(ValidateName(name), ValidateEmail(email))` is
free on success. A collection, such as a list or a LINQ query, goes to the overloads that take an `IEnumerable`.

## Side effects and changing a failure

To log or record metrics without breaking the chain, use `Tap` for a success and `TapFailure` for a failure; both return
the result unchanged. To replace a failure, for example to add context or turn a low-level code into a domain one, use
`MapFailure`; a success passes through unchanged:

```csharp
Result<User> user = FindUser(id)
    .TapFailure(failure => logger.LogWarning("Lookup failed: {Code}", failure.Code))
    .MapFailure(failure => new Failure("User.NotFound", failure.Error))
    .Tap(found => metrics.Increment("users.found"));
```

The non-generic `Result` has the same three members; its `Tap` takes a delegate with no value. `MapFailure` throws
`ArgumentNullException` if its delegate returns `null`.

## Kinds of failure

`NotFoundFailure`, `ConflictFailure` and `UnauthorizedFailure` are plain `Failure`s with a name for what went wrong, and
`ValidationFailure` also holds the messages for each field. Match on the kind, for example to choose an HTTP status:

```csharp
Result<User> user = FindUser(id);   // new NotFoundFailure("User.NotFound", "No such user.")

int status = user switch
{
    User => 200,
    NotFoundFailure => 404,
    ConflictFailure => 409,
    UnauthorizedFailure => 401,
    ValidationFailure => 422,
    Failure => 500,
};

Result<Order> order = ValidationFailure.ForField("Quantity", "Must be positive.");
```

Derive a record from a kind for a more specific failure, such as `record UserNotFound() : NotFoundFailure("User.NotFound",
"No such user.")`; it still matches `NotFoundFailure`. Like every `Failure`, none of them can be the value type of a
`Result<T>` (`CSPP0001`). Two kinds with the same code and error are not equal.

## Recovering, extracting and combining values

```csharp
Result<int> port = ReadPort(config).Recover(8080);                       // a failure becomes a success
Result<User> user = FromCache(id).OrElse(failure => FromDatabase(id));   // try another source
int value = Parse(text).GetValueOrThrow();                               // throws FailureException on a failure
Result<User> found = Result.From(users.FirstOrDefault(), new Failure("User.NotFound", "No such user."));
Result<(int First, string Second)> both = Parse(a).Zip(Name(b));         // the first failure wins
Result<int> flat = nested.Flatten();                                     // Result<Result<int>> to Result<int>

result.Match(value => Console.WriteLine(value), failure => logger.LogWarning(failure.Error));
```

`Result.From` takes a nullable reference or a nullable value. `FailureException` holds the failure in `Failure`, and
`Result.ThrowIfFailure()` throws it for the non-generic `Result`. Use `Result.CombineAll` instead of `Zip` to report
every failure.

## Turning exceptions into failures

To call code that throws, such as `int.Parse` or a file API, use `Result.Try`. It returns the value, or a failure if the
code throws. The failure is an `ExceptionFailure`, which has the code `Failure.Exception` and keeps the exception in
`Cause`, unless you pass `onException`, which receives the exception and returns the failure to use, for example after
logging it:

```csharp
Result<int> parsed = Result.Try(() => int.Parse(text));
Result<int> quantity = Result.Try(() => int.Parse(text), _ => new Failure("Quantity.Invalid", "Not a number."));
Result saved = Result.Try(
    () => File.WriteAllText(path, content),
    exception =>
    {
        logger.LogError(exception, "Save failed");
        return new Failure("Save.Failed", exception.Message);
    });
```

`Result.TryAsync` does the same for asynchronous code:

```csharp
Result<string> content = await Result.TryAsync(() => File.ReadAllTextAsync(path, cancellationToken));
```

**`Try` and `TryAsync` differ on cancellation.** `Try` catches every exception, including `OperationCanceledException`.
`TryAsync` catches every exception except `OperationCanceledException`, so a cancelled operation still ends as
cancelled. Pass `onException` to `Try` and rethrow there if cancellation must propagate. A lambda that assigns a value, such as
`() => done = true`, returns that value and so creates a `Result<T>`; write `() => { done = true; }` for a `Result`.
`onException` must not return `null`.

## Asynchronous steps

For a step that runs asynchronously, such as a database or HTTP call, use `MapAsync`, `BindAsync` and `MatchAsync`.
`Map`, `Bind` and `Match` (and the `Async` versions) also work directly on a `Task<Result<T>>`, so an async chain needs
only one `await`:

```csharp
Result<Receipt> receipt = await FindOrderAsync(id)          // Task<Result<Order>>
    .Bind(Validate)                                         // Result<Order> Validate(Order order)
    .BindAsync(order => ChargeAsync(order, cancellationToken)); // Task<Result<Receipt>> ChargeAsync(...)
```

The other members work on a `Task<Result<T>>` too, so a chain doesn't stop after the first `await`: `Tap`, `TapAsync`,
`TapFailure`, `MapFailure`, `Ensure`, `ToResult` and `GetValueOrDefault`. The non-generic `Result` and `Task<Result>`
have `Map`, `Bind`, `Match`, `Tap`, `TapFailure`, `MapFailure` and the `Async` versions of the steps that take
asynchronous delegates. `ValueTask<Result<T>>` has `Map`, `Bind` and `Match`.

A step that needs a `CancellationToken` can take it as an argument, so the delegate doesn't have to capture it:

```csharp
Result<Receipt> receipt = await FindOrderAsync(id)
    .BindAsync((order, token) => ChargeAsync(order, token), cancellationToken);
```

A `null` delegate or task throws `ArgumentNullException` when the member is called, not when its task is awaited.

## The non-generic `Result`

For the non-generic `Result`, return `Result.Success` or a `Failure`. It has `Match`, `Map` and `Bind` too, with
delegates that take no value, so steps returning `Result` and `Result<T>` chain together:

```csharp
Result Validate(Order order);
Result<Receipt> Charge(Order order);

Result<Receipt> receipt = FindOrder(id)
    .Bind(order => Validate(order).Map(() => order))  // keep the order once validation passes
    .Bind(Charge);

Result saved = Save(order).Bind(() => Notify(order)); // Result Save(Order), Result Notify(Order)
string status = saved.Match(() => "Saved", failure => failure.Error);
```

`Result<T>.Bind` also takes a step that returns a `Result`, and `ToResult()` drops a `Result<T>`'s value, keeping only
whether it succeeded.

## Null and default values

A success value may be `null` when `T` allows it (for example `Result<string?>`). It is still a success: `IsSuccess` is
`true`, and `Match`, `Map`, `Bind` and `GetValueOrDefault` pass the `null` to the success delegate or return it.

In a `switch`, a `null` value matches a `null` arm, not the type arm, as with any other `null`:

```csharp
string text = result switch
{
    null => "no value",
    string value => value,
    Failure failure => failure.Error,
};
```

Without the `null` arm the compiler warns (CS8655), and a `null` value throws `SwitchExpressionException`. C# doesn't
allow a nullable type pattern such as `string? value`, so to handle `null` and non-null values in one place, use
`Match`. For the same reason, `HasValue` and `TryGetValue(out T)` return `false` for a `null` value; check `IsSuccess`
instead.

A `default` result is a failure carrying `Failure.Uninitialized`, which has its own code and error so it can't be
confused with `Failure.Unknown`. It is equal to, and has the same hash code as, a result created from
`Failure.Uninitialized`.