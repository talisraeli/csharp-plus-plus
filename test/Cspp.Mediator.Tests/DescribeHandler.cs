namespace Cspp.Mediator.Tests;

internal sealed class DescribeHandler : IQueryHandler<Describe, string>
{
    public Task<string> Handle(Describe query, CancellationToken cancellationToken)
    {
        return Task.FromResult($"value {query.Value}");
    }
}