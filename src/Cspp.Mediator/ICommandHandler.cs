namespace Cspp.Mediator;

/// <summary>
/// Handles one kind of command.
/// </summary>
/// <typeparam name="TCommand">The command type.</typeparam>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
public interface ICommandHandler<in TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    /// <summary>
    /// Handles <paramref name="command" />.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="cancellationToken">A token to cancel the work.</param>
    /// <returns>A task that completes with the response.</returns>
    Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken);
}