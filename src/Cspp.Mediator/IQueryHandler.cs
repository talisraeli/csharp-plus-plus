namespace Cspp.Mediator;

/// <summary>
/// Handles one kind of query.
/// </summary>
/// <typeparam name="TQuery">The query type.</typeparam>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
public interface IQueryHandler<in TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    /// <summary>
    /// Handles <paramref name="query" />.
    /// </summary>
    /// <param name="query">The query.</param>
    /// <param name="cancellationToken">A token to cancel the work.</param>
    /// <returns>A task that completes with the response.</returns>
    Task<TResponse> Handle(TQuery query, CancellationToken cancellationToken);
}