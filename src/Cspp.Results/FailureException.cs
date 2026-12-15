namespace Cspp.Results;

/// <summary>
/// The exception <c>GetValueOrThrow</c> throws for a result that is a failure.
/// </summary>
public sealed class FailureException : InvalidOperationException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FailureException" /> class.
    /// </summary>
    /// <param name="failure">The failure the result held. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException"><paramref name="failure" /> is <see langword="null" />.</exception>
    public FailureException(Failure failure)
        : base(Describe(failure))
    {
        Failure = failure;
    }

    /// <summary>
    /// Gets the failure the result held. Never <see langword="null" />.
    /// </summary>
    public Failure Failure { get; }

    private static string Describe(Failure failure)
    {
        ArgumentNullException.ThrowIfNull(failure);

        return $"The result is a failure. {failure}";
    }
}