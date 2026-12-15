namespace Cspp.Mediator.Tests;

internal abstract class AbstractHandler : ICommandHandler<Add, int>
{
    public abstract Task<int> Handle(Add command, CancellationToken cancellationToken);
}