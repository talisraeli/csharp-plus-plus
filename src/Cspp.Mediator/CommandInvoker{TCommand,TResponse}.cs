namespace Cspp.Mediator;

/// <summary>
/// Calls the handler of one command type.
/// </summary>
/// <typeparam name="TCommand">The command type.</typeparam>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
internal sealed class CommandInvoker<TCommand, TResponse> : CommandInvoker<TResponse>
    where TCommand : ICommand<TResponse>
{
    internal override Task<TResponse> Invoke(
        IServiceProvider services,
        ICommand<TResponse> command,
        CancellationToken cancellationToken)
    {
        if (services.GetService(typeof(ICommandHandler<TCommand, TResponse>))
            is not ICommandHandler<TCommand, TResponse> handler)
        {
            throw new InvalidOperationException(
                $"No handler is registered for the command {typeof(TCommand)}. Register an " +
                $"{typeof(ICommandHandler<TCommand, TResponse>)}.");
        }

        return handler.Handle((TCommand)command, cancellationToken);
    }
}