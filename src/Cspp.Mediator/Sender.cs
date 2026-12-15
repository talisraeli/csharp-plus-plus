using System.Collections.Concurrent;

namespace Cspp.Mediator;

/// <summary>
/// An <see cref="ISender" /> that finds handlers in an <see cref="IServiceProvider" />.
/// </summary>
/// <remarks>
/// Register it with the lifetime of the handlers, usually scoped, so that it resolves them from the current scope. It
/// builds a small invoker for each command and query type the first time that type is sent, which uses
/// <see cref="Type.MakeGenericType" />; code that is trimmed or compiled ahead of time should inject handlers directly
/// instead.
/// </remarks>
/// <param name="services">The provider the handlers are resolved from. Cannot be <see langword="null" />.</param>
public sealed class Sender(IServiceProvider services) : ISender
{
    private readonly IServiceProvider services = services ?? throw new ArgumentNullException(nameof(services));

    /// <inheritdoc />
    public Task<TResponse> Send<TResponse>(ICommand<TResponse> command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        CommandInvoker<TResponse> invoker = CommandInvokers<TResponse>.Cache.GetOrAdd(
            command.GetType(),
            static commandType => (CommandInvoker<TResponse>)Activator.CreateInstance(
                typeof(CommandInvoker<,>).MakeGenericType(commandType, typeof(TResponse)))!);

        return invoker.Invoke(services, command, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TResponse> Send<TResponse>(IQuery<TResponse> query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        QueryInvoker<TResponse> invoker = QueryInvokers<TResponse>.Cache.GetOrAdd(
            query.GetType(),
            static queryType => (QueryInvoker<TResponse>)Activator.CreateInstance(
                typeof(QueryInvoker<,>).MakeGenericType(queryType, typeof(TResponse)))!);

        return invoker.Invoke(services, query, cancellationToken);
    }

    // One cache per response type, keyed by the command's or query's own type.
    private static class CommandInvokers<TResponse>
    {
        internal static readonly ConcurrentDictionary<Type, CommandInvoker<TResponse>> Cache = new();
    }

    private static class QueryInvokers<TResponse>
    {
        internal static readonly ConcurrentDictionary<Type, QueryInvoker<TResponse>> Cache = new();
    }
}