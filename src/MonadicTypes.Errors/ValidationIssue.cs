using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes;

/// <summary>Describes the diagnostic severity of a validation issue.</summary>
/// <example>
/// <code language="csharp">
/// ValidationIssue issue = new("discount", "DISCOUNT_UNUSUAL", "The discount is unusually high.", ValidationSeverity.Warning);
/// </code>
/// </example>
[SuppressMessage("Design", "CA1028:Enum Storage should be Int32", Justification = "The byte underlying type is published API and keeps the values that embed it compact; widening it would be a breaking change (do not erode the developer surface).")]
public enum ValidationSeverity : byte
{
    /// <summary>The input is invalid and processing cannot continue.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationSeverity severity = ValidationSeverity.Error;
    /// </code>
    /// </example>
    Error = 0,
    /// <summary>The input is accepted but potentially problematic.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationSeverity severity = ValidationSeverity.Warning;
    /// </code>
    /// </example>
    Warning = 1,
    /// <summary>Informational validation feedback.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationSeverity severity = ValidationSeverity.Information;
    /// </code>
    /// </example>
    Information = 2,
}

/// <summary>A public-safe validation failure associated with an input path.</summary>
/// <example>
/// <code language="csharp">
/// ValidationIssue issue = new("lines[0].quantity", "QUANTITY_INVALID", "Quantity must be positive.");
/// </code>
/// </example>
public readonly record struct ValidationIssue
{
    /// <summary>Creates a validation issue with stable machine and human-readable fields.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationIssue issue = new("email", "EMAIL_INVALID", "Email is invalid.");
    /// </code>
    /// </example>
    /// <param name="path">Input path or member the issue applies to; may be empty but not null.</param>
    /// <param name="code">Stable machine-readable issue code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Public-safe description of the issue; must not be null.</param>
    /// <param name="severity">Diagnostic severity; defaults to <see cref="ValidationSeverity.Error"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="path"/>, <paramref name="code"/>, or <paramref name="message"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="code"/> is empty or whitespace.</exception>
    public ValidationIssue(
        string path,
        string code,
        string message,
        ValidationSeverity severity = ValidationSeverity.Error)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(message);

        Path = path;
        Code = code;
        Message = message;
        Severity = severity;
    }

    /// <summary>Gets the input path or member associated with the issue.</summary>
    /// <example>
    /// <code language="csharp">
    /// string path = issue.Path;
    /// </code>
    /// </example>
    public string Path { get; }
    /// <summary>Gets the stable machine-readable issue code.</summary>
    /// <example>
    /// <code language="csharp">
    /// string code = issue.Code;
    /// </code>
    /// </example>
    public string Code { get; }
    /// <summary>Gets the human-readable validation message.</summary>
    /// <example>
    /// <code language="csharp">
    /// string message = issue.Message;
    /// </code>
    /// </example>
    public string Message { get; }
    /// <summary>Gets the issue severity.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationSeverity severity = issue.Severity;
    /// </code>
    /// </example>
    public ValidationSeverity Severity { get; }
}
