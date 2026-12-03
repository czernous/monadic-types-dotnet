namespace MonadicTypes.Tests;

public class ValidationErrorsTests
{
    private static readonly ValidationIssue Required = new("email", "REQUIRED", "Email is required.");

    [Fact]
    public void Constructor_RejectsADefaultIssueFromAnArray() =>
        Assert.Throws<ArgumentException>(static () => new ValidationErrors(Required, default));

    [Fact]
    public void Constructor_RejectsADefaultIssueFromASequence() =>
        Assert.Throws<ArgumentException>(static () => new ValidationErrors(Issues(Required, default)));

    [Fact]
    public void Create_RejectsAMapperThatReturnsADefaultIssue()
    {
        string[] failures = ["email", "name"];

        _ = Assert.Throws<ArgumentException>(() => ValidationErrors.Create(
            failures,
            static failure => IsEmail(failure) ? Required : default));
        _ = Assert.Throws<ArgumentException>(() => ValidationErrors.Create(
            failures,
            Required,
            static (failure, required) => IsEmail(failure) ? required : default));
    }

    [Fact]
    public void Constructor_FromASequence_KeepsItsOwnCopyInOrder()
    {
        ValidationIssue format = new("email", "FORMAT", "Email is invalid.");
        List<ValidationIssue> source = [Required, format];

        ValidationErrors errors = new(source);
        source.Clear();

        Assert.Equal([Required, format], errors);
    }

    [Fact]
    public void Constructor_FromALazySequence_KeepsEveryIssueInOrder()
    {
        ValidationIssue format = new("email", "FORMAT", "Email is invalid.");

        ValidationErrors errors = new(Issues(Required, format));

        Assert.Equal([Required, format], errors);
    }

    private static bool IsEmail(string failure) => string.Equals(failure, "email", StringComparison.Ordinal);

    private static IEnumerable<ValidationIssue> Issues(params ValidationIssue[] issues)
    {
        foreach (ValidationIssue issue in issues)
        {
            yield return issue;
        }
    }
}
