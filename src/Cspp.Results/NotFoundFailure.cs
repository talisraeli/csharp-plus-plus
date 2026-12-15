namespace Cspp.Results;

/// <summary>
/// A failure because something that was asked for doesn't exist, such as a record with an unknown id.
/// </summary>
/// <remarks>
/// Derive a record from it for a more specific cause. A derived record gets its own generated <c>ToString</c>.
/// </remarks>
public record NotFoundFailure : Failure
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotFoundFailure" /> class.
    /// </summary>
    /// <param name="code">The failure code, such as <c>User.NotFound</c>. Cannot be null, empty, or whitespace.</param>
    /// <param name="error">The error message. Cannot be null, empty, or whitespace.</param>
    /// <exception cref="ArgumentNullException"><paramref name="code" /> or <paramref name="error" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="code" /> or <paramref name="error" /> is empty or whitespace.</exception>
    public NotFoundFailure(string code, string error)
        : base(code, error)
    {
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return base.ToString();
    }
}