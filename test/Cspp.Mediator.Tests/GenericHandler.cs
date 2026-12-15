namespace Cspp.Mediator.Tests;

internal sealed class GenericHandler<T> : ICommandHandler<Add, int>
{
    public Task<int> Handle(Add command, CancellationToken cancellationToken)
    {
        return Task.FromResult(0);
    }
}