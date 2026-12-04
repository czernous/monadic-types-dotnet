using static MonadicTypes.Architecture.Tests.Allocation.Allocations;

namespace MonadicTypes.Architecture.Tests.Allocation;

internal static partial class AllocationProbes
{
    private static readonly AllocationProbe[] ErrorsProbes =
    [
        new("M:MonadicTypes.Error.#ctor(MonadicTypes.ErrorType,System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => new Error(ErrorType.Conflict, "CONFLICT", "The value conflicts.", isMessagePublic: true, cause: null))),
        new("M:MonadicTypes.Error.#ctor(System.String,System.String)",
            static () => PerCall(0, static _ => new Error("FAILED", "The operation failed."))),
        new("M:MonadicTypes.Error.Cancelled(System.String,System.String,System.Exception)",
            static () => PerCall(0, static _ => Error.Cancelled("CANCELLED", "The operation was cancelled.", cause: null))),
        new("P:MonadicTypes.Error.Cause",
            static () => PerCall(F.ErrWithCause, static error => error.Cause)),
        new("P:MonadicTypes.Error.Code",
            static () => PerCall(F.Err, static error => error.Code)),
        new("M:MonadicTypes.Error.Conflict(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.Conflict("CONFLICT", "The value conflicts.", isMessagePublic: true, cause: null))),
        new("M:MonadicTypes.Error.Custom(System.Int32,System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.Custom(422, "CUSTOM", "A custom failure.", isMessagePublic: true, cause: null))),
        new("M:MonadicTypes.Error.Equals(MonadicTypes.Error)",
            static () => PerCall(F.Err, static error => error.Equals(F.ErrCopy))),
        new("M:MonadicTypes.Error.Failure(System.String)",
            static () => PerCall(0, static _ => Error.Failure("The operation failed."))),
        new("M:MonadicTypes.Error.Failure(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.Failure("FAILED", "The operation failed.", isMessagePublic: false, cause: null))),
        new("M:MonadicTypes.Error.Forbidden(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.Forbidden("FORBIDDEN", "Not allowed.", isMessagePublic: true, cause: null))),
        new("M:MonadicTypes.Error.GetHashCode",
            static () => PerCall(F.Err, static error => error.GetHashCode())),
        new("M:MonadicTypes.Error.IO(System.String)",
            static () => PerCall(0, static _ => Error.IO("The read failed."))),
        new("M:MonadicTypes.Error.IO(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.IO("IO", "The read failed.", isMessagePublic: false, cause: null))),
        new("P:MonadicTypes.Error.IsFault",
            static () => PerCall(F.Err, static error => error.IsFault)),
        new("P:MonadicTypes.Error.IsMessagePublic",
            static () => PerCall(F.Err, static error => error.IsMessagePublic)),
        new("P:MonadicTypes.Error.Message",
            static () => PerCall(F.Err, static error => error.Message)),
        new("M:MonadicTypes.Error.NotFound(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.NotFound("MISSING", "The value does not exist.", isMessagePublic: true, cause: null))),
        new("P:MonadicTypes.Error.NumericType",
            static () => PerCall(F.Err, static error => error.NumericType)),
        new("M:MonadicTypes.Error.RateLimited(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.RateLimited("LIMITED", "Too many requests.", isMessagePublic: true, cause: null))),
        new("M:MonadicTypes.Error.System(System.String)",
            static () => PerCall(0, static _ => Error.System("The system failed."))),
        new("M:MonadicTypes.Error.System(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.System("SYSTEM", "The system failed.", isMessagePublic: false, cause: null))),

        // ThrowCause throws on both paths: the retained cause when there is one, a new exception when not.
        // Rethrowing one cause repeatedly would append to its remote stack trace on every call, so the success
        // path gets a fresh cause per call and is measured once.
        new("M:MonadicTypes.Error.ThrowCause",
            static () => Cold(static () => Error.Unexpected(new InvalidOperationException("Planted cause."), "UNEXPECTED"), static error =>
            {
                try
                {
                    error.ThrowCause();
                    return 0;
                }
                catch (InvalidOperationException)
                {
                    return 1;
                }
            }),
            static () => PerCall(F.Err, static error =>
            {
                try
                {
                    error.ThrowCause();
                    return 0;
                }
                catch (InvalidOperationException)
                {
                    return 1;
                }
            })),
        new("M:MonadicTypes.Error.Timeout(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.Timeout("TIMEOUT", "The operation timed out.", isMessagePublic: true, cause: null))),
        new("M:MonadicTypes.Error.ToString",
            static () => PerCall<object, string?>(F.Err, static error => error.ToString())),
        new("M:MonadicTypes.Error.ToString(System.String,System.IFormatProvider)",
            static () => PerCall(F.Err, static error => error.ToString(format: null, formatProvider: null))),
        new("M:MonadicTypes.Error.TryFormat(System.Span{System.Char},System.Int32@,System.ReadOnlySpan{System.Char},System.IFormatProvider)",
            static () => PerCall(F.Err, static error =>
            {
                Span<char> buffer = stackalloc char[256];
                return error.TryFormat(buffer, out int written, default, provider: null) ? written : -1;
            })),
        new("P:MonadicTypes.Error.Type",
            static () => PerCall(F.Err, static error => error.Type)),
        new("M:MonadicTypes.Error.Unauthorized(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.Unauthorized("UNAUTHORIZED", "Sign in first.", isMessagePublic: true, cause: null))),
        new("M:MonadicTypes.Error.Unavailable(System.String,System.String,System.Boolean,System.Exception)",
            static () => PerCall(0, static _ => Error.Unavailable("UNAVAILABLE", "Try again later.", isMessagePublic: true, cause: null))),
        new("M:MonadicTypes.Error.Unexpected(System.Exception,System.String)",
            static () => PerCall(F.Boom, static cause => Error.Unexpected(cause, "UNEXPECTED"))),
        new("M:MonadicTypes.Error.Unexpected(System.String)",
            static () => PerCall(0, static _ => Error.Unexpected("Something unexpected happened."))),
        new("M:MonadicTypes.Error.Validation(System.String)",
            static () => PerCall(0, static _ => Error.Validation("The value is invalid."))),
        new("M:MonadicTypes.Error.Validation(System.String,System.String,System.Exception)",
            static () => PerCall(0, static _ => Error.Validation("INVALID", "The value is invalid.", cause: null))),

        new("F:MonadicTypes.ErrorType.BadGateway", static () => PerCall(0, static _ => ErrorType.BadGateway)),
        new("F:MonadicTypes.ErrorType.Cancelled", static () => PerCall(0, static _ => ErrorType.Cancelled)),
        new("F:MonadicTypes.ErrorType.Conflict", static () => PerCall(0, static _ => ErrorType.Conflict)),
        new("F:MonadicTypes.ErrorType.ContentTooLarge", static () => PerCall(0, static _ => ErrorType.ContentTooLarge)),
        new("F:MonadicTypes.ErrorType.Custom", static () => PerCall(0, static _ => ErrorType.Custom)),
        new("F:MonadicTypes.ErrorType.Failure", static () => PerCall(0, static _ => ErrorType.Failure)),
        new("F:MonadicTypes.ErrorType.Forbidden", static () => PerCall(0, static _ => ErrorType.Forbidden)),
        new("F:MonadicTypes.ErrorType.Gone", static () => PerCall(0, static _ => ErrorType.Gone)),
        new("F:MonadicTypes.ErrorType.Locked", static () => PerCall(0, static _ => ErrorType.Locked)),
        new("F:MonadicTypes.ErrorType.NotAcceptable", static () => PerCall(0, static _ => ErrorType.NotAcceptable)),
        new("F:MonadicTypes.ErrorType.NotFound", static () => PerCall(0, static _ => ErrorType.NotFound)),
        new("F:MonadicTypes.ErrorType.NotImplemented", static () => PerCall(0, static _ => ErrorType.NotImplemented)),
        new("F:MonadicTypes.ErrorType.PaymentRequired", static () => PerCall(0, static _ => ErrorType.PaymentRequired)),
        new("F:MonadicTypes.ErrorType.PreconditionFailed", static () => PerCall(0, static _ => ErrorType.PreconditionFailed)),
        new("F:MonadicTypes.ErrorType.PreconditionRequired", static () => PerCall(0, static _ => ErrorType.PreconditionRequired)),
        new("F:MonadicTypes.ErrorType.RateLimited", static () => PerCall(0, static _ => ErrorType.RateLimited)),
        new("F:MonadicTypes.ErrorType.RequestTimeout", static () => PerCall(0, static _ => ErrorType.RequestTimeout)),
        new("F:MonadicTypes.ErrorType.Timeout", static () => PerCall(0, static _ => ErrorType.Timeout)),
        new("F:MonadicTypes.ErrorType.Unauthorized", static () => PerCall(0, static _ => ErrorType.Unauthorized)),
        new("F:MonadicTypes.ErrorType.Unavailable", static () => PerCall(0, static _ => ErrorType.Unavailable)),
        new("F:MonadicTypes.ErrorType.Unexpected", static () => PerCall(0, static _ => ErrorType.Unexpected)),
        new("F:MonadicTypes.ErrorType.Uninitialized", static () => PerCall(0, static _ => ErrorType.Uninitialized)),
        new("F:MonadicTypes.ErrorType.UnprocessableContent", static () => PerCall(0, static _ => ErrorType.UnprocessableContent)),
        new("F:MonadicTypes.ErrorType.UnsupportedMediaType", static () => PerCall(0, static _ => ErrorType.UnsupportedMediaType)),
        new("F:MonadicTypes.ErrorType.Validation", static () => PerCall(0, static _ => ErrorType.Validation)),

        new("M:MonadicTypes.IErrorConvertible`1.ToError",
            static () => PerCall(default(DomainError), static error => Through.Convert(error))),
        new("M:MonadicTypes.ResultErrorExtensions.BindWidened``4(MonadicTypes.Result{``0,``1}@,System.Func{``0,MonadicTypes.Result{``2,``3}})",
            static () => PerCall(F.Ok, static result => result.BindWidened(static value => Result<long, DomainError>.Ok(value + 1L))),
            static () => PerCall(F.Ok, static result => result.BindWidened(static _ => Result<long, DomainError>.Fail(default)))),
        new("M:MonadicTypes.ResultErrorExtensions.BindWidened``5(MonadicTypes.Result{``0,``1}@,``2,System.Func{``0,``2,MonadicTypes.Result{``3,``4}})",
            static () => PerCall(F.Ok, static result => result.BindWidened(1L, static (value, step) => Result<long, DomainError>.Ok(value + step))),
            static () => PerCall(F.Ok, static result => result.BindWidened(1, static (_, _) => Result<long, DomainError>.Fail(default)))),

        new("M:MonadicTypes.ValidationErrors.#ctor(MonadicTypes.ValidationIssue[])",
            static () => PerCall(F.Issues, static issues => new ValidationErrors(issues))),
        new("M:MonadicTypes.ValidationErrors.#ctor(System.Collections.Generic.IEnumerable{MonadicTypes.ValidationIssue})",
            static () => PerCall<IEnumerable<ValidationIssue>, ValidationErrors>(F.Issues, static issues => new ValidationErrors(issues))),
        new("M:MonadicTypes.ValidationErrors.AsSpan",
            static () => PerCall(F.Validation, static errors => errors.AsSpan().Length)),
        new("P:MonadicTypes.ValidationErrors.Count",
            static () => PerCall(F.Validation, static errors => errors.Count)),
        new("M:MonadicTypes.ValidationErrors.Create``1(System.Collections.Generic.IReadOnlyList{``0},System.Func{``0,MonadicTypes.ValidationIssue})",
            static () => PerCall(F.FailureCodes, static codes => ValidationErrors.Create(codes, static code => F.Issues[code - 1]))),
        new("M:MonadicTypes.ValidationErrors.Create``2(System.Collections.Generic.IReadOnlyList{``0},``1)",
            static () => PerCall(F.FailureCodes, static codes => ValidationErrors.Create<int, IssueOf>(codes, default))),
        new("M:MonadicTypes.ValidationErrors.Create``2(System.Collections.Generic.IReadOnlyList{``0},``1,System.Func{``0,``1,MonadicTypes.ValidationIssue})",
            static () => PerCall(F.FailureCodes, static codes => ValidationErrors.Create(codes, F.Issues, static (code, issues) => issues[code - 1]))),
        new("M:MonadicTypes.ValidationErrors.GetEnumerator",
            static () => PerCall(F.Validation, static errors =>
            {
                using IEnumerator<ValidationIssue> enumerator = errors.GetEnumerator();
                return enumerator.MoveNext();
            })),
        new("P:MonadicTypes.ValidationErrors.Item(System.Int32)",
            static () => PerCall(F.Validation, static errors => errors[0])),
        new("M:MonadicTypes.ValidationIssue.#ctor(System.String,System.String,System.String,MonadicTypes.ValidationSeverity)",
            static () => PerCall(0, static _ => new ValidationIssue("name", "REQUIRED", "Name is required.", ValidationSeverity.Error))),
        new("P:MonadicTypes.ValidationIssue.Code",
            static () => PerCall(F.Issues[0], static issue => issue.Code)),
        new("P:MonadicTypes.ValidationIssue.Message",
            static () => PerCall(F.Issues[0], static issue => issue.Message)),
        new("P:MonadicTypes.ValidationIssue.Path",
            static () => PerCall(F.Issues[0], static issue => issue.Path)),
        new("P:MonadicTypes.ValidationIssue.Severity",
            static () => PerCall(F.Issues[0], static issue => issue.Severity)),
        new("F:MonadicTypes.ValidationSeverity.Error", static () => PerCall(0, static _ => ValidationSeverity.Error)),
        new("F:MonadicTypes.ValidationSeverity.Information", static () => PerCall(0, static _ => ValidationSeverity.Information)),
        new("F:MonadicTypes.ValidationSeverity.Warning", static () => PerCall(0, static _ => ValidationSeverity.Warning)),
    ];
}
