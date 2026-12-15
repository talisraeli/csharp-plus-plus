namespace Cspp.Mediator.Tests;

internal sealed class RecordingQueryDecorator(
    IQueryHandler<Describe, string> inner,
    List<string> log,
    string name)
    : QueryHandlerDecorator<Describe, string>(inner)
{
    public override async Task<string> Handle(Describe query, CancellationToken cancellationToken)
    {
        log.Add($"{name} before");
        string result = await base.Handle(query, cancellationToken);
        log.Add($"{name} after");
        return result;
    }
}