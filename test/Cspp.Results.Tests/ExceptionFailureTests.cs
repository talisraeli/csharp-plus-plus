namespace Cspp.Results.Tests;

/// <summary>
/// Tests for <see cref="ExceptionFailure" />.
/// </summary>
public class ExceptionFailureTests
{
    [Test]
    public void Constructor_KeepsTheExceptionAndUsesItsMessage()
    {
        InvalidOperationException exception = new("boom");

        ExceptionFailure failure = new(exception);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failure.Cause, Is.SameAs(exception));
            Assert.That(failure.Code, Is.EqualTo(Failure.Exception.Code));
            Assert.That(failure.Error, Is.EqualTo("boom"));
        }
    }

    [Test]
    public void Constructor_WithEmptyMessage_UsesTheDefaultError()
    {
        ExceptionFailure failure = new(new ExceptionWithoutMessage());

        Assert.That(failure.Error, Is.EqualTo(Failure.Exception.Error));
    }

    [Test]
    public void Constructor_WithNullException_ThrowsArgumentNullException()
    {
        Assert.That(() => new ExceptionFailure(null!), Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void Equals_ForTheSameException_IsTrue()
    {
        InvalidOperationException exception = new("boom");

        ExceptionFailure first = new(exception);
        ExceptionFailure second = new(exception);

        Assert.That(first, Is.EqualTo(second));
    }

    [Test]
    public void Equals_ForDifferentExceptions_IsFalse()
    {
        Assert.That(
            new ExceptionFailure(new InvalidOperationException("boom")),
            Is.Not.EqualTo(new ExceptionFailure(new InvalidOperationException("boom"))));
    }

    private sealed class ExceptionWithoutMessage : Exception
    {
        public override string Message => string.Empty;
    }
}