namespace Cspp.Results;

/// <summary>
/// A failure because the caller isn't authenticated or isn't allowed to do this.
/// </summary>
/// <remarks>
/// Derive a record from it for a more specific cause. A derived record gets its own generated <c>ToString</c>.
/// </remarks>
public record UnauthorizedFailure : Failure
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnauthorizedFailure" /> class.
    /// </summary>
    /// <param name="code">The failure code, such as <c>Auth.Required</c>. Cannot be null, empty, or whitespace.</param>
    /// <param name="error">The error message. Cannot be null, empty, or whitespace.</param>
    /// <exception cref="ArgumentNullException"><paramref name="code" /> or <paramref name="error" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="code" /> or <paramref name="error" /> is empty or whitespace.</exception>
    public UnauthorizedFailure(string code, string error)
        : base(code, error)
    {
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return base.ToString();
    }
}