namespace Cspp.Mediator;

/// <summary>
/// Marks a query: a request to read state, handled by an <see cref="IQueryHandler{TQuery, TResponse}" />.
/// </summary>
/// <remarks>
/// A marker only. It tells readers, and the decorators and registrations you write, that the request doesn't change
/// state.
/// </remarks>
/// <typeparam name="TResponse">The type the handler returns.</typeparam>
public interface IQuery<TResponse>;