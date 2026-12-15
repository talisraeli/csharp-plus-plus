namespace Cspp.Mediator.Tests;

/// <summary>
/// Tests for the decorator base classes and <see cref="HandlerDecoration" />.
/// </summary>
public class DecoratorTests
{
    [Test]
    public async Task CommandDecorator_WithoutOverride_PassesThrough()
    {
        ICommandHandler<Add, int> handler = new PassThrough(new AddHandler());

        Assert.That(await handler.Handle(new Add(1, 2), CancellationToken.None), Is.EqualTo(3));
    }

    [Test]
    public async Task DecorateWith_LastDecoratorIsOutermost()
    {
        List<string> log = [];

        ICommandHandler<Add, int> handler = new AddHandler()
            .DecorateWith(inner => new RecordingCommandDecorator(inner, log, "validation"))
            .DecorateWith(inner => new RecordingCommandDecorator(inner, log, "logging"));
        int result = await handler.Handle(new Add(1, 2), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(3));
            Assert.That(
                log,
                Is.EqualTo(new[] { "logging before", "validation before", "validation after", "logging after" }));
        }
    }

    [Test]
    public async Task DecorateWith_ForQueries_LastDecoratorIsOutermost()
    {
        List<string> log = [];

        IQueryHandler<Describe, string> handler = new DescribeHandler()
            .DecorateWith(inner => new RecordingQueryDecorator(inner, log, "cache"))
            .DecorateWith(inner => new RecordingQueryDecorator(inner, log, "logging"));
        string result = await handler.Handle(new Describe(1), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo("value 1"));
            Assert.That(log, Is.EqualTo(new[] { "logging before", "cache before", "cache after", "logging after" }));
        }
    }

    [Test]
    public async Task Decorator_CanReturnWithoutCallingTheHandler()
    {
        List<string> log = [];
        ICommandHandler<Add, int> handler = new AddHandler()
            .DecorateWith(inner => new ShortCircuitDecorator(inner))
            .DecorateWith(inner => new RecordingCommandDecorator(inner, log, "logging"));

        int result = await handler.Handle(new Add(1, 2), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result, Is.EqualTo(-1));
            Assert.That(log, Is.EqualTo(new[] { "logging before", "logging after" }));
        }
    }

    [Test]
    public void DecorateWith_WithNullArguments_ThrowsArgumentNullException()
    {
        ICommandHandler<Add, int> handler = new AddHandler();
        IQueryHandler<Describe, string> queryHandler = new DescribeHandler();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => handler.DecorateWith(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => handler.DecorateWith(_ => null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => queryHandler.DecorateWith(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => queryHandler.DecorateWith(_ => null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(
                () => HandlerDecoration.DecorateWith<Add, int>(null!, inner => inner),
                Throws.TypeOf<ArgumentNullException>());
        }
    }

    [Test]
    public void DecoratorConstructors_WithNullInner_ThrowArgumentNullException()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => new PassThrough(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => new PassThroughQuery(null!), Throws.TypeOf<ArgumentNullException>());
        }
    }

    private sealed class PassThrough(ICommandHandler<Add, int> inner) : CommandHandlerDecorator<Add, int>(inner);

    private sealed class PassThroughQuery(IQueryHandler<Describe, string> inner)
        : QueryHandlerDecorator<Describe, string>(inner);
}