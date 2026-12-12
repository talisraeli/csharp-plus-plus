namespace Cspp.Results.Tests;

/// <summary>
/// Tests for <see cref="NotFoundFailure" />, <see cref="ConflictFailure" />, <see cref="UnauthorizedFailure" /> and
/// <see cref="ValidationFailure" />.
/// </summary>
public class FailureKindTests
{
    [Test]
    public void SimpleKinds_KeepCodeAndErrorAndAreFailures()
    {
        Failure[] failures =
        [
            new NotFoundFailure("User.NotFound", "No such user."),
            new ConflictFailure("User.Duplicate", "Already exists."),
            new UnauthorizedFailure("Auth.Required", "Sign in."),
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failures[0].Code, Is.EqualTo("User.NotFound"));
            Assert.That(failures[1].Error, Is.EqualTo("Already exists."));
            Assert.That(failures[2].ToString(), Is.EqualTo("Auth.Required: Sign in."));
            Assert.That(failures[0].ToString(), Is.EqualTo("User.NotFound: No such user."));
        }
    }

    [Test]
    public void SimpleKinds_WithBlankArguments_Throw()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => new NotFoundFailure(" ", "x"), Throws.TypeOf<ArgumentException>());
            Assert.That(() => new ConflictFailure("x", null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => new UnauthorizedFailure(string.Empty, "x"), Throws.TypeOf<ArgumentException>());
        }
    }

    [Test]
    public void SimpleKinds_DifferentKindsWithSameCodeAndError_AreNotEqual()
    {
        Failure notFound = new NotFoundFailure("X", "y");
        Failure conflict = new ConflictFailure("X", "y");

        Assert.That(notFound, Is.Not.EqualTo(conflict));
        Assert.That(notFound, Is.EqualTo(new NotFoundFailure("X", "y")));
    }

    [Test]
    public void SimpleKinds_CanBeDerivedFromAndMatchedByKind()
    {
        Result<int> result = new UserNotFound();

        string text = result switch
        {
            int => "value",
            NotFoundFailure => "not found",
            Failure => "other",
        };

        Assert.That(text, Is.EqualTo("not found"));
    }

    [Test]
    public void ValidationFailure_ForField_HoldsOneMessage()
    {
        ValidationFailure failure = ValidationFailure.ForField("Email", "Required.");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failure.Code, Is.EqualTo(ValidationFailure.DefaultCode));
            Assert.That(failure.Errors["Email"], Is.EqualTo(new[] { "Required." }));
            Assert.That(failure.Errors, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public void ValidationFailure_KeepsFieldOrderAndJoinsRepeatedFields()
    {
        ValidationFailure failure = new(
            [
                new KeyValuePair<string, string[]>("Name", ["Empty."]),
                new KeyValuePair<string, string[]>("Email", ["Required."]),
                new KeyValuePair<string, string[]>("Name", ["Too short."]),
            ]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failure.Errors.Keys, Is.EqualTo(new[] { "Name", "Email" }));
            Assert.That(failure.Errors["Name"], Is.EqualTo(new[] { "Empty.", "Too short." }));
        }
    }

    [Test]
    public void ValidationFailure_CopiesTheInput()
    {
        string[] messages = ["Required."];
        ValidationFailure failure = new([new KeyValuePair<string, string[]>("Email", messages)]);

        messages[0] = "Changed.";

        Assert.That(failure.Errors["Email"], Is.EqualTo(new[] { "Required." }));
    }

    [Test]
    public void ValidationFailure_WithInvalidErrors_Throws()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => new ValidationFailure(null!), Throws.TypeOf<ArgumentNullException>());
            Assert.That(() => new ValidationFailure([]), Throws.TypeOf<ArgumentException>());
            Assert.That(
                () => new ValidationFailure([new KeyValuePair<string, string[]>("A", [])]),
                Throws.TypeOf<ArgumentException>());
            Assert.That(
                () => new ValidationFailure([new KeyValuePair<string, string[]>("A", [" "])]),
                Throws.TypeOf<ArgumentException>());
            Assert.That(
                () => new ValidationFailure([new KeyValuePair<string, string[]>(" ", ["x"])]),
                Throws.TypeOf<ArgumentException>());
            Assert.That(
                () => new ValidationFailure([new KeyValuePair<string, string[]>("A", null!)]),
                Throws.TypeOf<ArgumentException>());
        }
    }

    [Test]
    public void ValidationFailure_Equals_ComparesFieldsAndMessagesByValue()
    {
        ValidationFailure first = ValidationFailure.ForField("Email", "Required.");
        ValidationFailure same = ValidationFailure.ForField("Email", "Required.");
        ValidationFailure otherMessage = ValidationFailure.ForField("Email", "Invalid.");
        ValidationFailure otherField = ValidationFailure.ForField("Name", "Required.");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(same));
            Assert.That(first.GetHashCode(), Is.EqualTo(same.GetHashCode()));
            Assert.That(first, Is.Not.EqualTo(otherMessage));
            Assert.That(first, Is.Not.EqualTo(otherField));
            Assert.That(first == same, Is.True);
        }
    }

    [Test]
    public void ValidationFailure_ToString_ListsEveryMessage()
    {
        ValidationFailure failure = new(
            [new KeyValuePair<string, string[]>("Email", ["Required.", "Invalid."])]);

        Assert.That(
            failure.ToString(),
            Is.EqualTo("Validation.Failed: One or more validation errors occurred. [Email: Required., Email: Invalid.]"));
    }

    [Test]
    public void ValidationFailure_WithCustomCodeAndError_KeepsThem()
    {
        ValidationFailure failure = new("Order.Invalid", "The order is invalid.", [new("Qty", ["Must be positive."])]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failure.Code, Is.EqualTo("Order.Invalid"));
            Assert.That(failure.Error, Is.EqualTo("The order is invalid."));
        }
    }

    private sealed record UserNotFound() : NotFoundFailure("User.NotFound", "No such user.");
}