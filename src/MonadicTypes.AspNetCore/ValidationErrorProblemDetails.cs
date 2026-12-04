using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MonadicTypes.AspNetCore;

/// <summary>Converts validation issues to strongly typed validation problem results.</summary>
/// <example>
/// <code language="csharp">
/// ValidationProblem problem = ValidationErrorProblemDetails.ToHttpResult(orderErrors, httpContext);
/// </code>
/// </example>
public static class ValidationErrorProblemDetails
{
    /// <summary>
    /// Groups validation issues by path and preserves their machine-readable codes. When any issue is a warning
    /// or information, the response also carries each issue's severity.
    /// </summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationProblem result = ValidationErrorProblemDetails.ToHttpResult(errors, httpContext);
    /// </code>
    /// </example>
    /// <param name="validationErrors">The validation issues to convert.</param>
    /// <param name="httpContext">An optional context supplying a fallback trace identifier.</param>
    /// <returns>A strongly typed validation problem result.</returns>
    public static ValidationProblem ToHttpResult(
        ValidationErrors validationErrors,
        HttpContext? httpContext = null)
    {
        ArgumentNullException.ThrowIfNull(validationErrors);

        ReadOnlySpan<ValidationIssue> issues = validationErrors.AsSpan();
        Dictionary<string, string[]> messages = new(issues.Length, StringComparer.Ordinal);
        Dictionary<string, string[]> codes = new(issues.Length, StringComparer.Ordinal);
        Dictionary<string, string[]>? severities = HasNonErrorSeverity(issues)
            ? new(issues.Length, StringComparer.Ordinal)
            : null;
        for (int index = 0; index < issues.Length; index++)
        {
            if (!messages.ContainsKey(issues[index].Path))
            {
                AddPath(issues, index, messages, codes, severities);
            }
        }

        Dictionary<string, object?> extensions = new(3, StringComparer.Ordinal)
        {
            ["codes"] = codes,
        };
        if (severities is not null)
        {
            extensions["severities"] = severities;
        }

        string? traceId = Activity.Current?.Id ?? httpContext?.TraceIdentifier;
        if (traceId is not null)
        {
            extensions["traceId"] = traceId;
        }

        return TypedResults.ValidationProblem(
            messages,
            title: "Validation failed",
            type: "urn:problem-type:validation",
            extensions: extensions);
    }

    /// <summary>Adds every issue that shares the path of the issue at <paramref name="first"/>, in order.</summary>
    /// <param name="issues">All issues.</param>
    /// <param name="first">The index of the first issue with this path.</param>
    /// <param name="messages">Messages by path.</param>
    /// <param name="codes">Codes by path.</param>
    /// <param name="severities">Severities by path, or <see langword="null"/> when every issue is an error.</param>
    private static void AddPath(
        ReadOnlySpan<ValidationIssue> issues,
        int first,
        Dictionary<string, string[]> messages,
        Dictionary<string, string[]> codes,
        Dictionary<string, string[]>? severities)
    {
        string path = issues[first].Path;
        int count = 1;
        for (int candidate = first + 1; candidate < issues.Length; candidate++)
        {
            count += string.Equals(path, issues[candidate].Path, StringComparison.Ordinal) ? 1 : 0;
        }

        string[] pathMessages = new string[count];
        string[] pathCodes = new string[count];
        string[]? pathSeverities = severities is null ? null : new string[count];
        int destination = 0;
        for (int candidate = first; candidate < issues.Length; candidate++)
        {
            ValidationIssue issue = issues[candidate];
            if (!string.Equals(path, issue.Path, StringComparison.Ordinal))
            {
                continue;
            }

            pathMessages[destination] = issue.Message;
            pathCodes[destination] = issue.Code;
            pathSeverities?[destination] = SeverityName(issue.Severity);
            destination++;
        }

        messages.Add(path, pathMessages);
        codes.Add(path, pathCodes);
        if (pathSeverities is not null)
        {
            severities!.Add(path, pathSeverities);
        }
    }

    /// <summary>
    /// Whether any issue is a warning or information. Only then does the response carry a
    /// <c language="csharp">severities</c> member, so the usual all-error response is unchanged and costs nothing
    /// more.
    /// </summary>
    /// <param name="issues">The issues to inspect.</param>
    /// <returns><see langword="true"/> when an issue's severity is not <see cref="ValidationSeverity.Error"/>.</returns>
    private static bool HasNonErrorSeverity(ReadOnlySpan<ValidationIssue> issues)
    {
        foreach (ValidationIssue issue in issues)
        {
            if (issue.Severity is not ValidationSeverity.Error)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The wire name of a severity.</summary>
    /// <param name="severity">The severity to name.</param>
    /// <returns>Its lower-case name.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="severity"/> is not a defined severity.</exception>
    private static string SeverityName(ValidationSeverity severity) => severity switch
    {
        ValidationSeverity.Error => "error",
        ValidationSeverity.Warning => "warning",
        ValidationSeverity.Information => "information",
        _ => throw new ArgumentOutOfRangeException(nameof(severity), severity, message: null),
    };
}
