namespace Cspp.Mediator;

/// <summary>
/// A handler class found in an assembly and the handler interface to register it as.
/// </summary>
/// <param name="Service">The closed handler interface, such as <c>ICommandHandler&lt;CreateTodo, Result&gt;</c>.</param>
/// <param name="Implementation">The class that implements it.</param>
public readonly record struct HandlerRegistration(Type Service, Type Implementation);