namespace Cspp.Results;

/// <summary>
/// A failure because the operation conflicts with the current state, such as a duplicate or a concurrent change.
/// </summary>
/// <remarks>
/// Derive a record from it for a more specific cause. A derived record gets its own generated <c>ToString</c>.
/// </remarks>
public record ConflictFailure : Failure
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConflictFailure" /> class.
    /// </summary>
    /// <param name="code">The failure code, such as <c>Order.Duplicate</c>. Cannot be null, empty, or whitespace.</param>
    /// <param name="error">The error message. Cannot be null, empty, or whitespace.</param>
    /// <exception cref="ArgumentNullException"><paramref name="code" /> or <paramref name="error" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="code" /> or <paramref name="error" /> is empty or whitespace.</exception>
    public ConflictFailure(string code, string error)
        : base(code, error)
    {
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return base.ToString();
    }
}