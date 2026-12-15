namespace Cspp.Mediator.Tests;

// A provider that holds a few services, so most tests need no container.
internal sealed class DictionaryServiceProvider(Dictionary<Type, object> services) : IServiceProvider
{
    public object? GetService(Type serviceType)
    {
        return services.GetValueOrDefault(serviceType);
    }
}