namespace Cspp.Results;

/// <summary>
/// The failure <c>Result.Try</c> and <c>Result.TryAsync</c> return when the code they run throws and the caller passes
/// no <c>onException</c> delegate. It keeps the exception in <see cref="Cause" />.
/// </summary>
/// <remarks>
/// Its <see cref="Failure.Code" /> is the same as <see cref="Failure.Exception" />, <c>Failure.Exception</c>. Two
/// exception failures are equal when they hold the same exception instance and the same message.
/// </remarks>
public sealed record ExceptionFailure : Failure
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExceptionFailure" /> class.
    /// </summary>
    /// <param name="cause">The exception that was thrown. Cannot be <see langword="null" />.</param>
    /// <exception cref="ArgumentNullException"><paramref name="cause" /> is <see langword="null" />.</exception>
    public ExceptionFailure(Exception cause)
        : base(Exception.Code, MessageOf(cause))
    {
        Cause = cause;
    }

    /// <summary>
    /// Gets the exception that was thrown. Never <see langword="null" />. Don't log or serialize it into a response
    /// without care: it can carry details, such as a stack trace, that callers shouldn't see.
    /// </summary>
    public Exception Cause { get; }

    private static string MessageOf(Exception cause)
    {
        ArgumentNullException.ThrowIfNull(cause);

        return string.IsNullOrWhiteSpace(cause.Message) ? Exception.Error : cause.Message;
    }
}