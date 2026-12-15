namespace Cspp.Mediator;

/// <summary>
/// Wraps handlers in decorators, in code, without a DI container.
/// </summary>
/// <remarks>
/// Each call wraps what the handler already is, so the decorator applied last is the outermost one and runs first:
/// <c>handler.DecorateWith(validation).DecorateWith(logging)</c> logs first, then validates, then runs the handler, so
/// logging sees a validation failure too. Use it in the factory you register a handler with.
/// </remarks>
public static class HandlerDecoration
{
    /// <summary>
    /// Wraps a command handler in the decorator <paramref name="decorate" /> creates.
    /// </summary>
    /// <param name="handler">The handler to wrap. Cannot be <see langword="null" />.</param>
    /// <param name="decorate">Creates the decorator from the handler it wraps. Cannot be <see langword="null" />.</param>
    /// <typeparam name="TCommand">The command type.</typeparam>
    /// <typeparam name="TResponse">The type the handler returns.</typeparam>
    /// <returns>The decorator, which is the new outermost handler.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="handler" /> or <paramref name="decorate" /> is <see langword="null" />, or
    /// <paramref name="decorate" /> returned <see langword="null" />.
    /// </exception>
    public static ICommandHandler<TCommand, TResponse> DecorateWith<TCommand, TResponse>(
        this ICommandHandler<TCommand, TResponse> handler,
        Func<ICommandHandler<TCommand, TResponse>, ICommandHandler<TCommand, TResponse>> decorate)
        where TCommand : ICommand<TResponse>
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(decorate);

        return decorate(handler) ?? throw new ArgumentNullException(nameof(decorate), "The decorator factory returned null.");
    }

    /// <summary>
    /// Wraps a query handler in the decorator <paramref name="decorate" /> creates.
    /// </summary>
    /// <param name="handler">The handler to wrap. Cannot be <see langword="null" />.</param>
    /// <param name="decorate">Creates the decorator from the handler it wraps. Cannot be <see langword="null" />.</param>
    /// <typeparam name="TQuery">The query type.</typeparam>
    /// <typeparam name="TResponse">The type the handler returns.</typeparam>
    /// <returns>The decorator, which is the new outermost handler.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="handler" /> or <paramref name="decorate" /> is <see langword="null" />, or
    /// <paramref name="decorate" /> returned <see langword="null" />.
    /// </exception>
    public static IQueryHandler<TQuery, TResponse> DecorateWith<TQuery, TResponse>(
        this IQueryHandler<TQuery, TResponse> handler,
        Func<IQueryHandler<TQuery, TResponse>, IQueryHandler<TQuery, TResponse>> decorate)
        where TQuery : IQuery<TResponse>
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(decorate);

        return decorate(handler) ?? throw new ArgumentNullException(nameof(decorate), "The decorator factory returned null.");
    }
}