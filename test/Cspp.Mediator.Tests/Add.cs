namespace Cspp.Mediator.Tests;

internal sealed record Add(int Left, int Right) : ICommand<int>;