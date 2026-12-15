namespace Cspp.Mediator;

/// <summary>
/// Sends a command or a query to its handler, when injecting the handler itself isn't practical.
/// </summary>
/// <remarks>
/// Prefer injecting the <see cref="ICommandHandler{TCommand, TResponse}" /> or
/// <see cref="IQueryHandler{TQuery, TResponse}" /> you need: it is explicit, and needs no lookup at run time.
/// </remarks>
public interface ISender
{
    /// <summary>
    /// Sends <paramref name="command" /> to its handler.
    /// </summary>
    /// <param name="command">The command. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A token to cancel the work.</param>
    /// <typeparam name="TResponse">The type the handler returns.</typeparam>
    /// <returns>A task that completes with the handler's response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="command" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">No handler is registered for the command.</exception>
    Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends <paramref name="query" /> to its handler.
    /// </summary>
    /// <param name="query">The query. Cannot be <see langword="null" />.</param>
    /// <param name="cancellationToken">A token to cancel the work.</param>
    /// <typeparam name="TResponse">The type the handler returns.</typeparam>
    /// <returns>A task that completes with the handler's response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="query" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">No handler is registered for the query.</exception>
    Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default);
}