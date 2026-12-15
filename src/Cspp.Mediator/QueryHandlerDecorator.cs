namespace Cspp.Mediator;

/// <summary>
/// A base class for a decorator that adds behavior, such as logging or caching, around a query handler.
/// </summary>
/// <remarks>
/// Override <see cref="Handle" /> to run code before or after <see cref="Inner" />, or instead of it, for example to
/// return a cached response. Apply decorators with
/// <see cref="HandlerDecoration" />.
/// </remarks>
/// <param name="inner">The handler to decorate. Cannot be <see langword="null" />.</param>
/// <typeparam name="TQuery">The query type.</typeparam>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
public abstract class QueryHandlerDecorator<TQuery, TResponse>(IQueryHandler<TQuery, TResponse> inner)
    : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    /// <summary>
    /// Gets the handler this decorator wraps.
    /// </summary>
    protected IQueryHandler<TQuery, TResponse> Inner { get; } =
        inner ?? throw new ArgumentNullException(nameof(inner));

    /// <inheritdoc />
    public virtual Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken)
    {
        return Inner.Handle(query, cancellationToken);
    }
}