namespace Cspp.Mediator;

/// <summary>
/// Calls the handler of a query whose type is known only at run time, without reflection per call.
/// </summary>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
internal abstract class QueryInvoker<TResponse>
{
    internal abstract Task<TResponse> Invoke(
        IServiceProvider services,
        IQuery<TResponse> query,
        CancellationToken cancellationToken);
}