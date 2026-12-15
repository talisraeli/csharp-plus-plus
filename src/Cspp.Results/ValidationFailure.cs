using System.Collections.ObjectModel;

using static System.String;

namespace Cspp.Results;

/// <summary>
/// A failure because input is invalid, with the messages for each field that failed.
/// </summary>
/// <remarks>
/// Its default <see cref="Failure.Code" /> is <c>Validation.Failed</c>. Two validation failures are equal when they have
/// the same code, error and the same messages for the same fields, in the same order. Field names compare ordinally.
/// </remarks>
public record ValidationFailure : Failure
{
    /// <summary>
    /// The code of a validation failure created without one.
    /// </summary>
    public const string DefaultCode = "Validation.Failed";

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationFailure" /> class with the default code and error.
    /// </summary>
    /// <param name="errors">
    /// The messages for each field that failed. Must contain at least one field, each with at least one message.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="errors" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="errors" /> is empty, or a field has no messages, a <see langword="null" /> or blank message, or a
    /// blank name.
    /// </exception>
    public ValidationFailure(IEnumerable<KeyValuePair<string, string[]>> errors)
        : this(DefaultCode, "One or more validation errors occurred.", errors)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationFailure" /> class.
    /// </summary>
    /// <param name="code">The failure code. Cannot be null, empty, or whitespace.</param>
    /// <param name="error">The error message. Cannot be null, empty, or whitespace.</param>
    /// <param name="errors">
    /// The messages for each field that failed. Must contain at least one field, each with at least one message.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="code" />, <paramref name="error" /> or <paramref name="errors" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="code" /> or <paramref name="error" /> is empty or whitespace, <paramref name="errors" /> is
    /// empty, or a field has no messages, a <see langword="null" /> or blank message, or a blank name.
    /// </exception>
    public ValidationFailure(string code, string error, IEnumerable<KeyValuePair<string, string[]>> errors)
        : base(code, error)
    {
        Errors = Validate(errors);
    }

    /// <summary>
    /// Gets the messages for each field that failed, in the order they were given. Never empty.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> Errors { get; }

    /// <summary>
    /// Creates a validation failure for one field with one message.
    /// </summary>
    /// <param name="field">The name of the field. Cannot be null, empty, or whitespace.</param>
    /// <param name="message">The message. Cannot be null, empty, or whitespace.</param>
    /// <returns>A validation failure with the default code and error.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="field" /> or <paramref name="message" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="field" /> or <paramref name="message" /> is empty or whitespace.</exception>
    public static ValidationFailure ForField(string field, string message)
    {
        return new ValidationFailure([new KeyValuePair<string, string[]>(field, [message])]);
    }

    /// <summary>
    /// Determines whether this failure and <paramref name="other" /> have the same code, error, fields and messages.
    /// </summary>
    /// <param name="other">The failure to compare with.</param>
    /// <returns><see langword="true" /> if both have the same code, error, fields and messages in the same order.</returns>
    public virtual bool Equals(ValidationFailure? other)
    {
        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return other is not null
            && EqualityContract == other.EqualityContract
            && Code == other.Code
            && Error == other.Error
            && Errors.Count == other.Errors.Count
            && Errors.Zip(other.Errors).All(pair => pair.First.Key == pair.Second.Key
                && pair.First.Value.SequenceEqual(pair.Second.Value));
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        HashCode hash = default;
        hash.Add(EqualityContract);
        hash.Add(Code);
        hash.Add(Error);
        foreach (KeyValuePair<string, IReadOnlyList<string>> field in Errors)
        {
            hash.Add(field.Key);
            foreach (string message in field.Value)
            {
                hash.Add(message);
            }
        }

        return hash.ToHashCode();
    }

    /// <summary>
    /// Describes the failure and every field, for example
    /// <c>Validation.Failed: One or more validation errors occurred. [Email: Required., Email: Invalid.]</c>.
    /// </summary>
    /// <returns>The code, the error, and each field's messages in order.</returns>
    public override string ToString()
    {
        return $"{Code}: {Error} [{Join(", ", Errors.SelectMany(field => field.Value.Select(message => $"{field.Key}: {message}")))}]";
    }

    private static ReadOnlyDictionary<string, IReadOnlyList<string>> Validate(
        IEnumerable<KeyValuePair<string, string[]>> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        // A list keeps the order the fields were given in; a field named twice has its messages joined.
        List<string> names = [];
        Dictionary<string, List<string>> byName = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, string[]> field in errors)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(field.Key, nameof(errors));
            if (field.Value is null || field.Value.Length == 0)
            {
                throw new ArgumentException($"The field '{field.Key}' has no messages.", nameof(errors));
            }

            if (field.Value.Any(IsNullOrWhiteSpace))
            {
                throw new ArgumentException($"The field '{field.Key}' has a blank message.", nameof(errors));
            }

            if (!byName.TryGetValue(field.Key, out List<string>? messages))
            {
                messages = [];
                byName[field.Key] = messages;
                names.Add(field.Key);
            }

            messages.AddRange(field.Value);
        }

        if (names.Count == 0)
        {
            throw new ArgumentException("At least one field is required.", nameof(errors));
        }

        // A dictionary enumerates in insertion order as long as nothing is removed from it.
        Dictionary<string, IReadOnlyList<string>> copy = new(names.Count, StringComparer.Ordinal);
        foreach (string name in names)
        {
            copy[name] = byName[name].AsReadOnly();
        }

        return new ReadOnlyDictionary<string, IReadOnlyList<string>>(copy);
    }
}