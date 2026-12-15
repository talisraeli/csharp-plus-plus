namespace Cspp.Mediator;

/// <summary>
/// Calls the handler of one query type.
/// </summary>
/// <typeparam name="TQuery">The query type.</typeparam>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
internal sealed class QueryInvoker<TQuery, TResponse> : QueryInvoker<TResponse>
    where TQuery : IQuery<TResponse>
{
    internal override Task<TResponse> Invoke(
        IServiceProvider services,
        IQuery<TResponse> query,
        CancellationToken cancellationToken)
    {
        if (services.GetService(typeof(IQueryHandler<TQuery, TResponse>))
            is not IQueryHandler<TQuery, TResponse> handler)
        {
            throw new InvalidOperationException(
                $"No handler is registered for the query {typeof(TQuery)}. Register an " +
                $"{typeof(IQueryHandler<TQuery, TResponse>)}.");
        }

        return handler.Handle((TQuery)query, cancellationToken);
    }
}