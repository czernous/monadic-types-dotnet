using System.Collections;

namespace MonadicTypes;

/// <summary>
/// Owns one or more validation issues. Allocation is confined to the failure
/// path; successful <see cref="Result{T, E}"/> values do not construct it.
/// </summary>
/// <example>
/// <code language="csharp">
/// Result&lt;Order, ValidationErrors&gt; rejected = new ValidationErrors(new ValidationIssue("quantity", "QUANTITY_INVALID", "Quantity must be positive."));
/// </code>
/// </example>
public sealed class ValidationErrors : IReadOnlyList<ValidationIssue>
{
    private readonly ValidationIssue[] _issues;

    /// <summary>Copies a non-empty sequence of validation issues.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationErrors errors = new(issues);
    /// </code>
    /// </example>
    /// <param name="issues">Issues to copy; at least one is required.</param>
    /// <exception cref="ArgumentNullException"><paramref name="issues"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="issues"/> contains no issues.</exception>
    public ValidationErrors(IEnumerable<ValidationIssue> issues)
        : this(RequireAny(Copy(issues), nameof(issues)), nameof(issues))
    {
    }

    /// <summary>Copies a non-empty array of validation issues.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationErrors errors = new(new ValidationIssue("email", "EMAIL_INVALID", "Email is invalid."), new ValidationIssue("name", "NAME_REQUIRED", "Name is required."));
    /// </code>
    /// </example>
    /// <param name="issues">Issues to copy; at least one is required.</param>
    /// <exception cref="ArgumentNullException"><paramref name="issues"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="issues"/> contains no issues.</exception>
    public ValidationErrors(params ValidationIssue[] issues)
        : this(RequireAny(Copy(issues), nameof(issues)), nameof(issues))
    {
    }

    /// <summary>Maps a third-party validation list without coupling to its assembly.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationErrors errors = ValidationErrors.Create(failures, MapFailure);
    /// </code>
    /// </example>
    /// <typeparam name="TFailure">Third-party validation failure type.</typeparam>
    /// <param name="failures">Failures to map; at least one is required.</param>
    /// <param name="map">Maps each failure to a validation issue, in list order.</param>
    /// <exception cref="ArgumentNullException"><paramref name="failures"/> or <paramref name="map"/> is null.</exception>
    /// <returns>The mapped issues, one per failure.</returns>
    /// <exception cref="ArgumentException"><paramref name="failures"/> is empty.</exception>
    public static ValidationErrors Create<TFailure>(
        IReadOnlyList<TFailure> failures,
        Func<TFailure, ValidationIssue> map)
    {
        ArgumentNullException.ThrowIfNull(failures);
        ArgumentNullException.ThrowIfNull(map);
        return CreateCore(failures, map);
    }

    /// <summary>Maps a third-party validation list with caller-owned state.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationErrors errors = ValidationErrors.Create(failures, "order", static (FieldFailure failure, string prefix) =&gt; new ValidationIssue(prefix + "." + failure.Field, failure.Code, failure.Message));
    /// </code>
    /// </example>
    /// <typeparam name="TFailure">Third-party validation failure type.</typeparam>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="failures">Failures to map; at least one is required.</param>
    /// <param name="state">State passed unchanged to <paramref name="map"/>.</param>
    /// <param name="map">Maps each failure to a validation issue, in list order.</param>
    /// <exception cref="ArgumentNullException"><paramref name="failures"/> or <paramref name="map"/> is null.</exception>
    /// <returns>The mapped issues, one per failure.</returns>
    /// <exception cref="ArgumentException"><paramref name="failures"/> is empty.</exception>
    public static ValidationErrors Create<TFailure, TState>(
        IReadOnlyList<TFailure> failures,
        TState state,
        Func<TFailure, TState, ValidationIssue> map)
    {
        ArgumentNullException.ThrowIfNull(failures);
        ArgumentNullException.ThrowIfNull(map);
        if (failures.Count == 0)
        {
            throw new ArgumentException("At least one validation failure is required.", nameof(failures));
        }

        ValidationIssue[] issues = new ValidationIssue[failures.Count];
        for (int index = 0; index < issues.Length; index++)
        {
            issues[index] = map(failures[index], state);
        }

        return new ValidationErrors(issues, nameof(map));
    }

    /// <summary>Maps a third-party validation list through an inlineable value function.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationErrors errors = ValidationErrors.Create(failures, new FieldFailureToIssue());
    /// </code>
    /// </example>
    /// <typeparam name="TFailure">Third-party validation failure type.</typeparam>
    /// <typeparam name="TMapper">Allocation-free callable that maps one failure to an issue.</typeparam>
    /// <param name="failures">Failures to map; at least one is required.</param>
    /// <param name="map">Maps each failure to a validation issue, in list order.</param>
    /// <exception cref="ArgumentNullException"><paramref name="failures"/> is null.</exception>
    /// <returns>The mapped issues, one per failure.</returns>
    /// <exception cref="ArgumentException"><paramref name="failures"/> is empty.</exception>
    public static ValidationErrors Create<TFailure, TMapper>(
        IReadOnlyList<TFailure> failures,
        TMapper map)
        where TMapper : struct, IValueFunction<TFailure, ValidationIssue>
    {
        ArgumentNullException.ThrowIfNull(failures);
        if (failures.Count == 0)
        {
            throw new ArgumentException("At least one validation failure is required.", nameof(failures));
        }

        ValidationIssue[] issues = new ValidationIssue[failures.Count];
        for (int index = 0; index < issues.Length; index++)
        {
            issues[index] = map.Invoke(failures[index]);
        }

        return new ValidationErrors(issues, nameof(map));
    }

    /// <summary>Gets the number of validation issues.</summary>
    /// <example>
    /// <code language="csharp">
    /// int count = errors.Count;
    /// </code>
    /// </example>
    public int Count => _issues.Length;
    /// <summary>Gets the issue at <paramref name="index"/>.</summary>
    /// <example>
    /// <code language="csharp">
    /// ValidationIssue first = errors[0];
    /// </code>
    /// </example>
    /// <param name="index">Zero-based position of the issue.</param>
    /// <exception cref="IndexOutOfRangeException"><paramref name="index"/> is negative or not less than <see cref="Count"/>.</exception>
    public ValidationIssue this[int index] => _issues[index];
    /// <summary>Returns a zero-allocation readonly view over the owned issues.</summary>
    /// <example>
    /// <code language="csharp">
    /// foreach (ref readonly ValidationIssue issue in errors.AsSpan()) Consume(issue);
    /// </code>
    /// </example>
    /// <returns>A span over the issues, in order.</returns>
    public ReadOnlySpan<ValidationIssue> AsSpan() => _issues;
    /// <summary>Returns an enumerator over the owned issues.</summary>
    /// <example>
    /// <code language="csharp">
    /// foreach (ValidationIssue issue in errors) Consume(issue);
    /// </code>
    /// </example>
    /// <returns>An enumerator that yields the issues in order.</returns>
    public IEnumerator<ValidationIssue> GetEnumerator() =>
        ((IEnumerable<ValidationIssue>)_issues).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _issues.GetEnumerator();

    /// <summary>Builds every instance from an array it owns, so each issue is checked in one place.</summary>
    /// <remarks>
    /// A default <see cref="ValidationIssue"/> has no code, path or message, and publishing one would fail far
    /// from the line that made it.
    /// </remarks>
    /// <param name="issues">The issues, in an array no caller holds.</param>
    /// <param name="parameterName">The public parameter a refused issue is reported against.</param>
    private ValidationErrors(ValidationIssue[] issues, string parameterName)
    {
        foreach (ValidationIssue issue in issues)
        {
            if (issue.Code is null)
            {
                throw new ArgumentException(
                    "A validation issue must be constructed with a path, code and message; default is not an issue.",
                    parameterName);
            }
        }

        _issues = issues;
    }

    private static ValidationIssue[] Copy(ValidationIssue[] issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        return [.. issues.AsSpan()];
    }

    /// <summary>Copies a sequence without LINQ.</summary>
    /// <remarks>
    /// A collection expression over an <see cref="IEnumerable{T}"/> compiles to <c language="csharp">Enumerable.ToArray</c>, and
    /// runtime packages do not call LINQ. A collection is copied straight into an array of its size; any other
    /// sequence is gathered in a <see cref="List{T}"/> first, which spreads into an array without LINQ.
    /// </remarks>
    /// <param name="issues">The sequence to copy.</param>
    /// <returns>A new array holding the issues in order.</returns>
    private static ValidationIssue[] Copy(IEnumerable<ValidationIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(issues);
        if (issues is ICollection<ValidationIssue> collection)
        {
            ValidationIssue[] copy = new ValidationIssue[collection.Count];
            collection.CopyTo(copy, 0);
            return copy;
        }

        return [.. new List<ValidationIssue>(issues)];
    }

    private static ValidationIssue[] RequireAny(ValidationIssue[] issues, string parameterName) =>
        issues.Length is 0
            ? throw new ArgumentException("At least one validation issue is required.", parameterName)
            : issues;

    private static ValidationErrors CreateCore<TFailure>(
        IReadOnlyList<TFailure> failures,
        Func<TFailure, ValidationIssue> map)
    {
        if (failures.Count == 0)
        {
            throw new ArgumentException("At least one validation failure is required.", nameof(failures));
        }

        ValidationIssue[] issues = new ValidationIssue[failures.Count];
        for (int index = 0; index < issues.Length; index++)
        {
            issues[index] = map(failures[index]);
        }

        return new ValidationErrors(issues, nameof(map));
    }
}
