namespace Cspp.Mediator;

/// <summary>
/// A base class for a decorator that adds behavior, such as logging or validation, around a command handler.
/// </summary>
/// <remarks>
/// Override <see cref="Handle" /> to run code before or after <see cref="Inner" />, or instead of it, for example to
/// return a failure without calling the handler. Each decorator handles one concern. Apply decorators with
/// <see cref="HandlerDecoration" />.
/// </remarks>
/// <param name="inner">The handler to decorate. Cannot be <see langword="null" />.</param>
/// <typeparam name="TCommand">The command type.</typeparam>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
public abstract class CommandHandlerDecorator<TCommand, TResponse>(ICommandHandler<TCommand, TResponse> inner)
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    /// <summary>
    /// Gets the handler this decorator wraps.
    /// </summary>
    protected ICommandHandler<TCommand, TResponse> Inner { get; } =
        inner ?? throw new ArgumentNullException(nameof(inner));

    /// <inheritdoc />
    public virtual Task<TResponse> Handle(TCommand command, CancellationToken cancellationToken)
    {
        return Inner.Handle(command, cancellationToken);
    }
}