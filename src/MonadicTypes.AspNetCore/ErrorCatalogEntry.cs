namespace MonadicTypes.AspNetCore;

/// <summary>
/// Describes one stable, publicly documented error returned by an endpoint.
/// This value is metadata only and is never created while handling a request.
/// </summary>
/// <example>
/// <code language="csharp">
/// ErrorCatalogEntry entry = new(ErrorType.NotFound, "USER_NOT_FOUND", "User not found.");
/// </code>
/// </example>
public readonly record struct ErrorCatalogEntry
{
    /// <summary>
    /// Zero means no override; validated HTTP errors fit alongside the category
    /// without increasing the entry's array stride.
    /// </summary>
    private readonly ushort _statusCode;

    /// <summary>Creates a documented error with an explicit HTTP error status.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorCatalogEntry entry = new(ErrorType.Conflict, "STALE", "Reload the resource.", 412);
    /// </code>
    /// </example>
    /// <param name="type">The initialized application error category.</param>
    /// <param name="code">The stable machine-readable error code.</param>
    /// <param name="description">The public description exposed in API documentation.</param>
    /// <param name="statusCode">HTTP error status from 400 through 599.</param>
    public ErrorCatalogEntry(ErrorType type, string code, string description, int statusCode)
        : this(type, code, description)
    {
        ErrorProblemDetails.ValidateStatusCode(statusCode);
        _statusCode = (ushort)statusCode;
    }

    /// <summary>Creates one documented error entry.</summary>
    /// <param name="type">The initialized category that determines the HTTP status.</param>
    /// <param name="code">The stable machine-readable error code.</param>
    /// <param name="description">The public description exposed in API documentation.</param>
    /// <example>
    /// <code language="csharp">
    /// ErrorCatalogEntry entry = new(ErrorType.Conflict, "VERSION_CONFLICT", "Resource changed.");
    /// </code>
    /// </example>
    public ErrorCatalogEntry(ErrorType type, string code, string description)
    {
        if (!ErrorCategories.IsNameable(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Type = type;
        Code = code;
        Description = description;
    }

    /// <summary>Gets the explicit HTTP status override, or null to use the category's default mapping.</summary>
    /// <example>
    /// <code language="csharp">
    /// int status = entry.StatusCode ?? ErrorProblemDetails.GetStatusCode(entry.Type);
    /// </code>
    /// </example>
    public int? StatusCode => _statusCode == 0 ? null : _statusCode;

    /// <summary>
    /// Builds the error this entry documents, so a code, its category and its description are written once. The
    /// description becomes the error's message and is public, since a catalog publishes it.
    /// </summary>
    /// <remarks>
    /// A <see cref="ErrorType.Custom"/> entry becomes <see cref="Error.Custom"/> with its <see cref="StatusCode"/> as
    /// the numeric type, so it needs one; without a status there is no number to give the error. Any other entry
    /// whose <see cref="StatusCode"/> differs from its category's own status is refused: the error would render with
    /// the category's status, and the caller would receive a different status from the one the catalog publishes.
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// return Result&lt;Order, Error&gt;.Fail(Catalog.OrderLocked.ToError());
    /// </code>
    /// </example>
    /// <returns>An error with this entry's category, code and description.</returns>
    /// <exception cref="InvalidOperationException">
    /// The entry is <see cref="ErrorType.Custom"/> without a <see cref="StatusCode"/>, publishes a status its category
    /// does not render as, or is uninitialized.
    /// </exception>
    public Error ToError() => (Type, _statusCode) switch
    {
        _ when Code is null => throw new InvalidOperationException("The error catalog entry is uninitialized."),
        (not ErrorType.Custom, 0) => new Error(Type, Code, Description, isMessagePublic: true),
        (not ErrorType.Custom, var status) when status == ErrorProblemDetails.GetStatusCode(Type) =>
            new Error(Type, Code, Description, isMessagePublic: true),
        (not ErrorType.Custom, _) => throw new InvalidOperationException(
            $"Catalog entry '{Code}' publishes status {_statusCode}, which a {Type} error does not render as; build it with Error.Custom instead."),
        (_, not 0) => Error.Custom(_statusCode, Code, Description, isMessagePublic: true),
        _ => throw new InvalidOperationException($"Custom catalog entry '{Code}' has no status code to become an error's numeric type."),
    };

    /// <summary>Gets the application category used for the default HTTP mapping when no status override is supplied.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType type = entry.Type;
    /// </code>
    /// </example>
    public ErrorType Type { get; }

    /// <summary>Gets the stable machine-readable error code.</summary>
    /// <example>
    /// <code language="csharp">
    /// string code = entry.Code;
    /// </code>
    /// </example>
    public string Code { get; }

    /// <summary>Gets the public description emitted into API documentation.</summary>
    /// <example>
    /// <code language="csharp">
    /// string description = entry.Description;
    /// </code>
    /// </example>
    public string Description { get; }

    internal void EnsureInitialized(string parameterName)
    {
        if (!ErrorCategories.IsNameable(Type)
            || string.IsNullOrWhiteSpace(Code)
            || string.IsNullOrWhiteSpace(Description))
        {
            throw new ArgumentException(
                "Every error catalog entry must be constructed and fully initialized.",
                parameterName);
        }
    }
}
