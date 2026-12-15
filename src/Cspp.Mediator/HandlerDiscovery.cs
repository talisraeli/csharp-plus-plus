using System.Reflection;

namespace Cspp.Mediator;

/// <summary>
/// Finds the command and query handlers in assemblies, so that any DI container can register them.
/// </summary>
public static class HandlerDiscovery
{
    /// <summary>
    /// Finds every concrete class in <paramref name="assemblies" />, public or not, that implements
    /// <see cref="ICommandHandler{TCommand, TResponse}" /> or <see cref="IQueryHandler{TQuery, TResponse}" />.
    /// </summary>
    /// <param name="assemblies">The assemblies to search. Cannot be <see langword="null" />.</param>
    /// <returns>
    /// One registration for each handler interface a class implements, in the order found. Open generic classes and
    /// abstract classes are skipped.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="assemblies" /> is <see langword="null" /> or contains <see langword="null" />.
    /// </exception>
    public static IReadOnlyList<HandlerRegistration> FindHandlers(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        List<HandlerRegistration> found = [];
        foreach (Assembly assembly in assemblies)
        {
            ArgumentNullException.ThrowIfNull(assembly);

            foreach (Type type in LoadableTypes(assembly))
            {
                if (!type.IsClass || type.IsAbstract || type.ContainsGenericParameters)
                {
                    continue;
                }

                foreach (Type service in type.GetInterfaces())
                {
                    if (IsHandlerInterface(service))
                    {
                        found.Add(new HandlerRegistration(service, type));
                    }
                }
            }
        }

        return found;
    }

    private static bool IsHandlerInterface(Type type)
    {
        if (!type.IsGenericType)
        {
            return false;
        }

        Type definition = type.GetGenericTypeDefinition();
        return definition == typeof(ICommandHandler<,>) || definition == typeof(IQueryHandler<,>);
    }

    // The types that could be loaded: an assembly with a missing dependency still has handlers worth finding.
    private static IEnumerable<Type> LoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>();
        }
    }
}