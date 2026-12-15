namespace Cspp.Mediator;

/// <summary>
/// Marks a command: a request to change state, handled by an <see cref="ICommandHandler{TCommand, TResponse}" />.
/// </summary>
/// <remarks>
/// A marker only. Write a command as an immutable record that holds just its data. <typeparamref name="TResponse" /> is
/// everything the handler returns, so a handler that can fail returns a result type such as <c>Result</c> or
/// <c>Result&lt;T&gt;</c> from Cspp.Results, and one that returns nothing can use any type you choose for it.
/// </remarks>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
public interface ICommand<TResponse>;