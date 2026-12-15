namespace Cspp.Mediator.Tests;

// A decorator that doesn't call the handler, like validation that fails.
internal sealed class ShortCircuitDecorator(ICommandHandler<Add, int> inner)
    : CommandHandlerDecorator<Add, int>(inner)
{
    public override Task<int> Handle(Add command, CancellationToken cancellationToken)
    {
        return Task.FromResult(-1);
    }
}