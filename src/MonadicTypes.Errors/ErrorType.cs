using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes;

/// <summary>Broad operational category used by adapters and telemetry policy.</summary>
/// <example>
/// <code language="csharp">
/// ErrorType category = ErrorType.Validation;
/// </code>
/// </example>
[SuppressMessage("Design", "CA1028:Enum Storage should be Int32", Justification = "The byte underlying type is published API and keeps the values that embed it compact; widening it would be a breaking change (do not erode the developer surface).")]
public enum ErrorType : byte
{
    /// <summary>An invalid default value that no constructed error may use.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Uninitialized;
    /// </code>
    /// </example>
    Uninitialized = 0,
    /// <summary>A general expected operational failure.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Failure;
    /// </code>
    /// </example>
    Failure = 1,
    /// <summary>An unexpected or internal failure.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Unexpected;
    /// </code>
    /// </example>
    Unexpected = 2,
    /// <summary>Invalid input or business-rule validation.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Validation;
    /// </code>
    /// </example>
    Validation = 3,
    /// <summary>A state or concurrency conflict.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Conflict;
    /// </code>
    /// </example>
    Conflict = 4,
    /// <summary>A requested resource does not exist.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.NotFound;
    /// </code>
    /// </example>
    NotFound = 5,
    /// <summary>Authentication is absent or invalid.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Unauthorized;
    /// </code>
    /// </example>
    Unauthorized = 6,
    /// <summary>The authenticated caller lacks permission.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Forbidden;
    /// </code>
    /// </example>
    Forbidden = 7,
    /// <summary>A dependency or service is temporarily unavailable.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Unavailable;
    /// </code>
    /// </example>
    Unavailable = 8,
    /// <summary>An operation exceeded its time budget.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Timeout;
    /// </code>
    /// </example>
    Timeout = 9,
    /// <summary>A caller exceeded a rate or quota limit.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.RateLimited;
    /// </code>
    /// </example>
    RateLimited = 10,
    /// <summary>An operation was cancelled.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Cancelled;
    /// </code>
    /// </example>
    Cancelled = 11,
    /// <summary>A consumer-defined category identified by <see cref="Error.NumericType"/>.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Custom;
    /// </code>
    /// </example>
    Custom = 12,
    /// <summary>A payment or entitlement requirement prevented the operation.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.PaymentRequired;
    /// </code>
    /// </example>
    PaymentRequired = 13,
    /// <summary>The requested representation is not acceptable.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.NotAcceptable;
    /// </code>
    /// </example>
    NotAcceptable = 14,
    /// <summary>The client took too long to send the request.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.RequestTimeout;
    /// </code>
    /// </example>
    RequestTimeout = 15,
    /// <summary>The requested resource was deliberately removed.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Gone;
    /// </code>
    /// </example>
    Gone = 16,
    /// <summary>A supplied request precondition was not met.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.PreconditionFailed;
    /// </code>
    /// </example>
    PreconditionFailed = 17,
    /// <summary>The request content exceeded the accepted limit.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.ContentTooLarge;
    /// </code>
    /// </example>
    ContentTooLarge = 18,
    /// <summary>The request media type is not supported.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.UnsupportedMediaType;
    /// </code>
    /// </example>
    UnsupportedMediaType = 19,
    /// <summary>The request was valid but could not be processed semantically.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.UnprocessableContent;
    /// </code>
    /// </example>
    UnprocessableContent = 20,
    /// <summary>The target resource is locked.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.Locked;
    /// </code>
    /// </example>
    Locked = 21,
    /// <summary>The request requires a precondition.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.PreconditionRequired;
    /// </code>
    /// </example>
    PreconditionRequired = 22,
    /// <summary>An upstream gateway returned an unusable response.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.BadGateway;
    /// </code>
    /// </example>
    BadGateway = 23,
    /// <summary>The requested operation is not implemented.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = ErrorType.NotImplemented;
    /// </code>
    /// </example>
    NotImplemented = 24,
}
