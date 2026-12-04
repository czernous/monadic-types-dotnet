using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace MonadicTypes;

/// <summary>
/// A structured error occurrence. <see cref="Code"/> identifies the failure
/// for machines and telemetry; <see cref="Message"/> is diagnostic text and is
/// exposed to clients only when <see cref="IsMessagePublic"/> is true.
/// </summary>
/// <example>
/// <code language="csharp">
/// Error error = Error.NotFound("USER_NOT_FOUND", "The user does not exist.");
/// </code>
/// </example>
public sealed record Error : ISpanFormattable
{
    private readonly object? _detail;

    private sealed class MessageAndCause(string message, Exception cause)
    {
        public string Message { get; } = message;
        public Exception Cause { get; } = cause;
    }

    /// <summary>Creates an error in a built-in category.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = new(ErrorType.NotFound, "USER_NOT_FOUND", "The user does not exist.", true);
    /// </code>
    /// </example>
    /// <param name="type">Built-in category; <c language="csharp">Uninitialized</c>, <c language="csharp">Custom</c>, and undefined values are rejected.</param>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="type"/> is not a built-in category.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="code"/> or <paramref name="message"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="code"/> is empty or whitespace.</exception>
    public Error(
        ErrorType type,
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null)
        : this(type, (int)type, code, message, isMessagePublic, cause)
    {
        if (type is ErrorType.Uninitialized or ErrorType.Custom or > ErrorType.NotImplemented)
        {
            throw new ArgumentOutOfRangeException(nameof(type));
        }
    }

    /// <summary>Creates a general failure with a private diagnostic message.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = new("ORDER_REJECTED", "The order was rejected by the payment step.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <exception cref="ArgumentNullException"><paramref name="code"/> or <paramref name="message"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="code"/> is empty or whitespace.</exception>
    public Error(string code, string message)
        : this(ErrorType.Failure, code, message)
    {
    }

    private Error(
        ErrorType type,
        int numericType,
        string code,
        string message,
        bool isMessagePublic,
        Exception? cause)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(message);

        Type = type;
        NumericType = numericType;
        Code = code;
        _detail = cause switch
        {
            null => message,
            _ when message.Equals(cause.Message, StringComparison.Ordinal) => cause,
            _ => new MessageAndCause(message, cause),
        };
        IsMessagePublic = isMessagePublic;
    }

    /// <summary>Gets the broad built-in category.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorType category = error.Type;
    /// </code>
    /// </example>
    public ErrorType Type { get; }
    /// <summary>Gets the stable numeric category, including custom categories.</summary>
    /// <example>
    /// <code language="csharp">
    /// int category = error.NumericType;
    /// </code>
    /// </example>
    public int NumericType { get; }
    /// <summary>Gets the stable machine-readable error code.</summary>
    /// <example>
    /// <code language="csharp">
    /// logger.LogWarning("Failure {Code}", error.Code);
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The error is a default, uninitialized instance.</exception>
    public string Code => field ?? throw UninitializedError();
    /// <summary>Gets the diagnostic message.</summary>
    /// <example>
    /// <code language="csharp">
    /// logger.LogWarning("{Message}", error.Message);
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The error is a default, uninitialized instance.</exception>
    public string Message => _detail switch
    {
        string message => message,
        Exception cause => cause.Message,
        MessageAndCause detail => detail.Message,
        _ => throw UninitializedError(),
    };
    /// <summary>Gets whether adapters may safely expose <see cref="Message"/> to clients.</summary>
    /// <example>
    /// <code language="csharp">
    /// string detail = error.IsMessagePublic ? error.Message : "Request failed.";
    /// </code>
    /// </example>
    public bool IsMessagePublic { get; }
    /// <summary>
    /// Gets whether this error is a fault on the serving side - something an operator should look at - rather
    /// than an outcome the caller caused or can correct.
    /// </summary>
    /// <remarks>
    /// <see cref="ErrorType.Failure"/>, <see cref="ErrorType.Unexpected"/>, <see cref="ErrorType.Unavailable"/>,
    /// <see cref="ErrorType.Timeout"/>, <see cref="ErrorType.BadGateway"/> and <see cref="ErrorType.NotImplemented"/>
    /// are faults; every other built-in category is the caller's to resolve. A <see cref="ErrorType.Custom"/> error
    /// is a fault unless its <see cref="NumericType"/> is an HTTP client-error status (400-499). This is the classification the Diagnostics package's automatic span status uses.
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// LogLevel level = error.IsFault ? LogLevel.Warning : LogLevel.Debug;
    /// </code>
    /// </example>
    public bool IsFault => Type is
        ErrorType.Failure or
        ErrorType.Unexpected or
        ErrorType.BadGateway or
        ErrorType.NotImplemented or
        ErrorType.Unavailable or
        ErrorType.Timeout
        || (Type is ErrorType.Custom && NumericType is not (>= 400 and <= 499));
    /// <summary>
    /// Retained exception for telemetry. Use <see cref="ThrowCause"/> rather than
    /// throwing this property directly when exception propagation is required.
    /// </summary>
    /// <example>
    /// <code language="csharp">
    /// Exception? cause = error.Cause;
    /// </code>
    /// </example>
    public Exception? Cause => _detail switch
    {
        Exception cause => cause,
        MessageAndCause detail => detail.Cause,
        _ => null,
    };

    /// <summary>Rethrows the retained cause while preserving its original stack trace.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (error.Cause is not null) error.ThrowCause();
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">No cause is retained.</exception>
    [DoesNotReturn]
    public void ThrowCause()
    {
        if (Cause is not { } cause)
        {
            throw new InvalidOperationException("This error does not retain an exception cause.");
        }

        ExceptionDispatchInfo.Throw(cause);
    }

    /// <summary>Creates a general failure with the default code.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Failure("Operation failed.");
    /// </code>
    /// </example>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <returns>The general failure.</returns>
    public static Error Failure(string message) =>
        new(ErrorType.Failure, "FAILURE", message);

    /// <summary>Creates a general failure with a caller-defined code and visibility.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Failure("ORDER_NOT_SHIPPED", "The order could not be shipped.", isMessagePublic: true);
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The general failure.</returns>
    public static Error Failure(
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null) =>
        new(ErrorType.Failure, code, message, isMessagePublic, cause);

    /// <summary>Creates an unexpected failure without a retained exception.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Unexpected("Unexpected failure.");
    /// </code>
    /// </example>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <returns>The unexpected failure.</returns>
    public static Error Unexpected(string message) =>
        new(ErrorType.Unexpected, "UNEXPECTED_FAILURE", message);

    /// <summary>Creates an unexpected failure that retains <paramref name="cause"/> for telemetry and rethrow.</summary>
    /// <example>
    /// <code language="csharp">
    /// catch (InvalidOperationException exception) { failure = Error.Unexpected(exception, "INVOICE_RENDER_FAILED"); }
    /// </code>
    /// </example>
    /// <param name="cause">Exception to retain; its message becomes the error message.</param>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <exception cref="ArgumentNullException"><paramref name="cause"/> is null.</exception>
    /// <returns>The unexpected failure.</returns>
    public static Error Unexpected(Exception cause, string code = "UNEXPECTED_FAILURE")
    {
        ArgumentNullException.ThrowIfNull(cause);
        return new(ErrorType.Unexpected, code, cause.Message, cause: cause);
    }

    /// <summary>Creates a public validation failure with the default code.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Validation("Email is invalid.");
    /// </code>
    /// </example>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <returns>The public validation failure.</returns>
    public static Error Validation(string message) =>
        new(ErrorType.Validation, "VALIDATION_FAILURE", message, isMessagePublic: true);

    /// <summary>Creates a public validation failure with a caller-defined code.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Validation("EMAIL_INVALID", "Email is invalid.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The public validation failure.</returns>
    public static Error Validation(string code, string message, Exception? cause = null) =>
        new(ErrorType.Validation, code, message, isMessagePublic: true, cause);

    /// <summary>Creates a conflict error.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Conflict("VERSION_CONFLICT", "The resource changed.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The conflict error.</returns>
    public static Error Conflict(
        string code,
        string message,
        bool isMessagePublic = true,
        Exception? cause = null) =>
        new(ErrorType.Conflict, code, message, isMessagePublic, cause);

    /// <summary>Creates a resource-not-found error.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.NotFound("USER_NOT_FOUND", "The user does not exist.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The not-found error.</returns>
    public static Error NotFound(
        string code,
        string message,
        bool isMessagePublic = true,
        Exception? cause = null) =>
        new(ErrorType.NotFound, code, message, isMessagePublic, cause);

    /// <summary>Creates an authentication-required error.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Unauthorized("AUTH_REQUIRED", "Authentication is required.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The authentication-required error.</returns>
    public static Error Unauthorized(
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null) =>
        new(ErrorType.Unauthorized, code, message, isMessagePublic, cause);

    /// <summary>Creates an authorization-denied error.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Forbidden("ACCESS_DENIED", "Access is denied.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The authorization-denied error.</returns>
    public static Error Forbidden(
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null) =>
        new(ErrorType.Forbidden, code, message, isMessagePublic, cause);

    /// <summary>Creates a service-unavailable error.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Unavailable("STORE_UNAVAILABLE", "Store unavailable.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The service-unavailable error.</returns>
    public static Error Unavailable(
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null) =>
        new(ErrorType.Unavailable, code, message, isMessagePublic, cause);

    /// <summary>Creates a timeout error.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Timeout("REQUEST_TIMEOUT", "The operation timed out.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The timeout error.</returns>
    public static Error Timeout(
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null) =>
        new(ErrorType.Timeout, code, message, isMessagePublic, cause);

    /// <summary>Creates a rate-limit error.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.RateLimited("RATE_LIMITED", "Try again later.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The rate-limit error.</returns>
    public static Error RateLimited(
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null) =>
        new(ErrorType.RateLimited, code, message, isMessagePublic, cause);

    /// <summary>Creates a cancellation error.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Cancelled("OPERATION_CANCELLED", "Operation cancelled.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The cancellation error.</returns>
    public static Error Cancelled(string code, string message, Exception? cause = null) =>
        new(ErrorType.Cancelled, code, message, cause: cause);

    /// <summary>Creates a consumer-defined error category with a positive numeric identifier.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.Custom(10_001, "VENDOR_REJECTED", "The vendor rejected the request.");
    /// </code>
    /// </example>
    /// <param name="numericType">Positive consumer-defined category identifier.</param>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="numericType"/> is zero or negative.</exception>
    /// <returns>The error in the consumer-defined category.</returns>
    public static Error Custom(
        int numericType,
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numericType);

        return new(ErrorType.Custom, numericType, code, message, isMessagePublic, cause);
    }

    /// <summary>Creates a general input/output failure with the standard code.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.IO("Unable to read the file.");
    /// </code>
    /// </example>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <returns>The input/output failure.</returns>
    public static Error IO(string message) =>
        new(ErrorType.Failure, "IO_FAILURE", message);

    /// <summary>Creates an input/output failure with a caller-defined code, visibility, and optional retained cause.</summary>
    /// <example>
    /// <code language="csharp">
    /// catch (IOException exception) { failure = Error.IO("RECEIPT_WRITE_FAILED", "The receipt could not be saved.", cause: exception); }
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The input/output failure.</returns>
    public static Error IO(
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null) =>
        new(ErrorType.Failure, code, message, isMessagePublic, cause);

    /// <summary>Creates an unexpected system failure with the standard code.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.System("System operation failed.");
    /// </code>
    /// </example>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <returns>The system failure.</returns>
    public static Error System(string message) =>
        new(ErrorType.Unexpected, "SYSTEM_FAILURE", message);

    /// <summary>Creates a system failure with a caller-defined code, visibility, and optional retained cause.</summary>
    /// <example>
    /// <code language="csharp">
    /// Error error = Error.System("CLOCK_UNAVAILABLE", "The system clock could not be read.");
    /// </code>
    /// </example>
    /// <param name="code">Stable machine-readable error code; must not be null, empty, or whitespace.</param>
    /// <param name="message">Diagnostic message; must not be null.</param>
    /// <param name="isMessagePublic">Whether adapters may expose <paramref name="message"/> to clients.</param>
    /// <param name="cause">Optional exception retained for telemetry and <see cref="ThrowCause"/>.</param>
    /// <returns>The system failure.</returns>
    public static Error System(
        string code,
        string message,
        bool isMessagePublic = false,
        Exception? cause = null) =>
        new(ErrorType.Unexpected, code, message, isMessagePublic, cause);

    /// <summary>Compares semantic fields and retained-cause identity.</summary>
    /// <example>
    /// <code language="csharp">
    /// bool equal = left.Equals(right);
    /// </code>
    /// </example>
    /// <param name="other">Value to compare with this instance.</param>
    /// <returns>True when both errors have the same category, code, message, visibility and retained cause.</returns>
    public bool Equals(Error? other) =>
        ReferenceEquals(this, other)
        || (other is not null
        && Type == other.Type
        && NumericType == other.NumericType
        && string.Equals(Code, other.Code, StringComparison.Ordinal)
        && string.Equals(Message, other.Message, StringComparison.Ordinal)
        && IsMessagePublic == other.IsMessagePublic
        && ReferenceEquals(Cause, other.Cause));

    /// <summary>Hashes the same fields used by <see cref="Equals(Error?)"/>.</summary>
    /// <example>
    /// <code language="csharp">
    /// int hash = error.GetHashCode();
    /// </code>
    /// </example>
    /// <returns>A hash code consistent with equality.</returns>
    public override int GetHashCode() => HashCode.Combine(
        (int)Type,
        NumericType,
        StringComparer.Ordinal.GetHashCode(Code),
        StringComparer.Ordinal.GetHashCode(Message),
        IsMessagePublic,
        Cause is null ? 0 : RuntimeHelpers.GetHashCode(Cause));

    /// <summary>Formats the error as <c language="text">[Code] Message</c>.</summary>
    /// <returns>The diagnostic representation.</returns>
    /// <example>
    /// <code language="csharp">
    /// string diagnostic = error.ToString();
    /// </code>
    /// </example>
    public override string ToString() => string.Create(
        GetFormattedLength(),
        this,
        static (destination, error) => error.Format(destination));

    /// <summary>Formats the error using the general format.</summary>
    /// <param name="format">Empty, null, or <c language="text">G</c>.</param>
    /// <param name="formatProvider">Ignored because error formatting is culture independent.</param>
    /// <returns>The diagnostic representation.</returns>
    /// <example>
    /// <code language="csharp">
    /// string diagnostic = error.ToString("G", null);
    /// </code>
    /// </example>
    /// <exception cref="FormatException"><paramref name="format"/> is not empty and is not <c language="text">G</c>.</exception>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        ValidateFormat(format);
        return ToString();
    }

    /// <summary>Attempts to write <c language="text">[Code] Message</c> into caller-owned storage.</summary>
    /// <param name="destination">Destination buffer.</param>
    /// <param name="charsWritten">Number of characters written, or zero when the buffer is too small.</param>
    /// <param name="format">Empty or <c language="text">G</c>.</param>
    /// <param name="provider">Ignored because error formatting is culture independent.</param>
    /// <returns>True when the complete representation was written.</returns>
    /// <example>
    /// <code language="csharp">
    /// Span&lt;char&gt; buffer = stackalloc char[128]; bool written = error.TryFormat(buffer, out int count, default, null);
    /// </code>
    /// </example>
    /// <exception cref="FormatException"><paramref name="format"/> is not empty and is not <c language="text">G</c>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryFormat(
        Span<char> destination,
        out int charsWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        ValidateFormat(format);
        int length = GetFormattedLength();
        if (destination.Length < length)
        {
            charsWritten = 0;
            return false;
        }

        Format(destination);
        charsWritten = length;
        return true;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetFormattedLength() => checked(Code.Length + Message.Length + 3);

    private void Format(Span<char> destination)
    {
        destination[0] = '[';
        Code.AsSpan().CopyTo(destination[1..]);
        int separator = Code.Length + 1;
        destination[separator] = ']';
        destination[separator + 1] = ' ';
        Message.AsSpan().CopyTo(destination[(separator + 2)..]);
    }

    private static void ValidateFormat(ReadOnlySpan<char> format)
    {
        if (!format.IsEmpty && !format.Equals("G", StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException($"The '{format}' error format is not supported.");
        }
    }

    private static InvalidOperationException UninitializedError() =>
        new("A default Error is uninitialized. Construct it with an error factory or constructor before use.");
}
