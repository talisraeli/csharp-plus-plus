namespace Cspp.Mediator;

/// <summary>
/// Calls the handler of a command whose type is known only at run time, without reflection per call.
/// </summary>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
internal abstract class CommandInvoker<TResponse>
{
    internal abstract Task<TResponse> Invoke(
        IServiceProvider services,
        ICommand<TResponse> command,
        CancellationToken cancellationToken);
}