using System.Reflection;

using Microsoft.Extensions.DependencyInjection;

namespace Cspp.Mediator.Tests;

/// <summary>
/// Tests for <see cref="HandlerDiscovery" />, and for registering what it finds with a DI container.
/// </summary>
public class HandlerDiscoveryTests
{
    [Test]
    public void FindHandlers_FindsInternalConcreteHandlers()
    {
        IReadOnlyList<HandlerRegistration> found = HandlerDiscovery.FindHandlers(typeof(AddHandler).Assembly);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                found,
                Does.Contain(new HandlerRegistration(typeof(ICommandHandler<Add, int>), typeof(AddHandler))));
            Assert.That(
                found,
                Does.Contain(new HandlerRegistration(typeof(IQueryHandler<Describe, string>), typeof(DescribeHandler))));
        }
    }

    [Test]
    public void FindHandlers_SkipsAbstractAndOpenGenericClasses()
    {
        IReadOnlyList<HandlerRegistration> found = HandlerDiscovery.FindHandlers(typeof(AddHandler).Assembly);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(found.Any(registration => registration.Implementation == typeof(AbstractHandler)), Is.False);
            Assert.That(found.Any(registration => registration.Implementation.IsGenericTypeDefinition), Is.False);
        }
    }

    [Test]
    public void FindHandlers_WithNullArguments_ThrowsArgumentNullException()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => HandlerDiscovery.FindHandlers(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => HandlerDiscovery.FindHandlers((Assembly)null!), Throws.TypeOf<ArgumentNullException>());
        }
    }

    [Test]
    public async Task Registration_WithDiContainer_WorksWithDecoratorsAndTheSender()
    {
        List<string> log = [];
        ServiceCollection services = new();
        services.AddSingleton(log);

        // The registration shown in docs/mediator.md: discovered handlers, then decorators in a factory.
        foreach (HandlerRegistration handler in HandlerDiscovery.FindHandlers(typeof(AddHandler).Assembly)
                     .Where(handler => handler.Implementation == typeof(AddHandler)
                         || handler.Implementation == typeof(DescribeHandler)))
        {
            services.AddScoped(handler.Implementation);
        }

        services.AddScoped<ICommandHandler<Add, int>>(provider => provider.GetRequiredService<AddHandler>()
            .DecorateWith(inner => new RecordingCommandDecorator(inner, log, "logging")));
        services.AddScoped<IQueryHandler<Describe, string>>(provider => provider.GetRequiredService<DescribeHandler>());
        services.AddScoped<ISender, Sender>();

        await using ServiceProvider root = services.BuildServiceProvider();
        await using AsyncServiceScope scope = root.CreateAsyncScope();
        ISender sender = scope.ServiceProvider.GetRequiredService<ISender>();

        int sum = await sender.Send(new Add(4, 5));
        string text = await scope.ServiceProvider.GetRequiredService<IQueryHandler<Describe, string>>()
            .Handle(new Describe(9), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sum, Is.EqualTo(9));
            Assert.That(text, Is.EqualTo("value 9"));
            Assert.That(log, Is.EqualTo(new[] { "logging before", "logging after" }));
        }
    }
}