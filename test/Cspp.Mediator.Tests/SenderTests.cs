namespace Cspp.Mediator.Tests;

/// <summary>
/// Tests for <see cref="Sender" />.
/// </summary>
public class SenderTests
{
    [Test]
    public async Task Send_Command_CallsItsHandler()
    {
        int sum = await NewSender().Send(new Add(2, 3));

        Assert.That(sum, Is.EqualTo(5));
    }

    [Test]
    public async Task Send_Query_CallsItsHandler()
    {
        string text = await NewSender().Send(new Describe(7));

        Assert.That(text, Is.EqualTo("value 7"));
    }

    [Test]
    public async Task Send_SameTypeTwice_UsesTheCachedInvoker()
    {
        Sender sender = NewSender();

        int first = await sender.Send(new Add(1, 1));
        int second = await sender.Send(new Add(2, 2));

        Assert.That((first, second), Is.EqualTo((2, 4)));
    }

    [Test]
    public async Task Send_PassesTheCancellationToken()
    {
        using CancellationTokenSource source = new();
        CancellationToken seen = default;
        Sender sender = new(new DictionaryServiceProvider(new Dictionary<Type, object>
        {
            [typeof(ICommandHandler<Add, int>)] = new TokenCapturingHandler(token => seen = token),
        }));

        await sender.Send(new Add(1, 1), source.Token);

        Assert.That(seen, Is.EqualTo(source.Token));
    }

    [Test]
    public void Send_WithoutAHandler_ThrowsAndNamesTheCommand()
    {
        Sender sender = NewSender();

        Assert.That(
            () => sender.Send(new Unhandled()),
            Throws.TypeOf<InvalidOperationException>().With.Message.Contains(nameof(Unhandled)));
    }

    [Test]
    public void Send_WithNull_ThrowsArgumentNullException()
    {
        Sender sender = NewSender();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => sender.Send((ICommand<int>)null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => sender.Send((IQuery<string>)null!), Throws.TypeOf<ArgumentNullException>());
        }
    }

    [Test]
    public void Constructor_WithNullServices_ThrowsArgumentNullException()
    {
        Assert.That(() => new Sender(null!), Throws.TypeOf<ArgumentNullException>());
    }

    private static Sender NewSender()
    {
        return new Sender(new DictionaryServiceProvider(new Dictionary<Type, object>
        {
            [typeof(ICommandHandler<Add, int>)] = new AddHandler(),
            [typeof(IQueryHandler<Describe, string>)] = new DescribeHandler(),
        }));
    }

    private sealed class TokenCapturingHandler(Action<CancellationToken> capture) : ICommandHandler<Add, int>
    {
        public Task<int> Handle(Add command, CancellationToken cancellationToken)
        {
            capture(cancellationToken);
            return Task.FromResult(0);
        }
    }
}