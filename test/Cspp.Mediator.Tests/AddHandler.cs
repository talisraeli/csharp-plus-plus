namespace Cspp.Mediator.Tests;

internal sealed class AddHandler : ICommandHandler<Add, int>
{
    public Task<int> Handle(Add command, CancellationToken cancellationToken)
    {
        return Task.FromResult(command.Left + command.Right);
    }
}