namespace Cspp.Mediator.Tests;

// A decorator that records when it runs, to check the order they apply in.
internal sealed class RecordingCommandDecorator(
    ICommandHandler<Add, int> inner,
    List<string> log,
    string name)
    : CommandHandlerDecorator<Add, int>(inner)
{
    public override async Task<int> Handle(Add command, CancellationToken cancellationToken)
    {
        log.Add($"{name} before");
        int result = await base.Handle(command, cancellationToken);
        log.Add($"{name} after");
        return result;
    }
}