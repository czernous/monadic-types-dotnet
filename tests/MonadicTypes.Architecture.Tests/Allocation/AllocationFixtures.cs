using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using MonadicTypes.AspNetCore;

namespace MonadicTypes.Architecture.Tests.Allocation;

/// <summary>
/// Values the probes read instead of building, so a measurement charges only what the operation under test
/// allocates: the error a failed result carries, the completed tasks a callback returns, and the HTTP results
/// a success mapper hands back are all constructed once, here.
/// </summary>
internal static class F
{
    public static readonly Error Err = Error.Validation("INVALID", "The value is invalid.");
    public static readonly Error ErrCopy = Error.Validation("INVALID", "The value is invalid.");
    public static readonly Error ErrWithCause = Error.Unexpected(new InvalidOperationException("Planted cause."), "UNEXPECTED");
    public static readonly InvalidOperationException Boom = new("The operation failed.");

    public static readonly Result<int, Error> Ok = Result<int, Error>.Ok(42);
    public static readonly Result<int, Error> Bad = Result<int, Error>.Fail(Err);
    public static readonly Result<long, Error> OkLong = Result<long, Error>.Ok(43);
    public static readonly Result<Unit, Error> UnitOk = Result.Ok<Error>();
    public static readonly Result<Unit, Error> UnitBad = Result.Fail(Err);
    public static readonly Result<Unit, Error>[] UnitsOk = [UnitOk, UnitOk, UnitOk];
    public static readonly Result<Unit, Error>[] UnitsBad = [UnitOk, UnitOk, UnitBad];
    public static readonly Result<int, Error>[] ResultsOk = [Ok, Ok, Ok];
    public static readonly Result<int, Error>[] ResultsBad = [Ok, Ok, Bad];
    public static readonly int[] Numbers = [1, 2, 3];
    public static readonly IReadOnlyList<int> NumberList = [1, 2, 3];

    public static readonly Option<int> Some = Option<int>.Some(42);
    public static readonly Option<int> None = Option<int>.None;
    public static readonly Option<string> SomeText = Option<string>.Some("value");
    public static readonly Option<string> NoText = Option<string>.None;

    public static readonly Result<Result<int, Error>, Error> NestedOk = Result<Result<int, Error>, Error>.Ok(Ok);
    public static readonly Result<Result<int, Error>, Error> NestedBad = Result<Result<int, Error>, Error>.Fail(Err);
    public static readonly Result<Option<int>, Error> OkSome = Result<Option<int>, Error>.Ok(Some);
    public static readonly Result<Option<int>, Error> OkNone = Result<Option<int>, Error>.Ok(None);
    public static readonly Result<Option<int>, Error> FailedOption = Result<Option<int>, Error>.Fail(Err);
    public static readonly Option<Result<int, Error>> SomeOk = Option<Result<int, Error>>.Some(Ok);
    public static readonly Option<Result<int, Error>> SomeBad = Option<Result<int, Error>>.Some(Bad);

    public static readonly Task<Result<int, Error>> TaskOk = Task.FromResult(Ok);
    public static readonly Task<Result<int, Error>> TaskBad = Task.FromResult(Bad);
    public static readonly Task<long> Task43 = Task.FromResult(43L);
    public static readonly Task<int> Task42 = Task.FromResult(42);
    public static readonly Task<Result<long, Error>> TaskOkLong = Task.FromResult(OkLong);
    public static readonly Task<Result<int, Error>> TaskRecovered = Task.FromResult(Result<int, Error>.Ok(0));

    public static readonly Result<int, ValidationErrors> ValidationOk = Result<int, ValidationErrors>.Ok(42);
    public static readonly ValidationErrors Validation = new(
        new ValidationIssue("name", "REQUIRED", "Name is required.", ValidationSeverity.Error),
        new ValidationIssue("age", "RANGE", "Age is out of range.", ValidationSeverity.Error));
    public static readonly Result<int, ValidationErrors> ValidationBad = Result<int, ValidationErrors>.Fail(Validation);
    public static readonly ValidationIssue[] Issues = [.. Validation];
    public static readonly IReadOnlyList<int> FailureCodes = [1, 2];
    public static readonly Result<int, DomainError> DomainOk = Result<int, DomainError>.Ok(42);
    public static readonly Result<int, DomainError> DomainBad = Result<int, DomainError>.Fail(default);

    public static readonly Ok<int> OkResult = TypedResults.Ok(42);
    public static readonly ProblemHttpResult Problem = TypedResults.Problem("failed");
    public static readonly DefaultHttpContext Http = new();
    public static readonly ErrorCatalogEntry[] Catalog =
    [
        new(ErrorType.Validation, "INVALID", "The value is invalid."),
        new(ErrorType.NotFound, "MISSING", "The value does not exist.", 404),
    ];
    public static readonly ErrorType[] Categories = [ErrorType.Validation, ErrorType.NotFound, ErrorType.Validation];
    public static readonly ErrorCatalogMetadata CatalogMetadata = new(Catalog);
    public static readonly ProducesErrorAttribute ProducesError = new(ErrorType.NotFound);
    public static readonly ProducesErrorCatalogAttribute ProducesCatalog = new(ErrorType.NotFound, "MISSING", "The value does not exist.");

    /// <summary>
    /// A completed ValueTask is the 0 B case; one that is still pending would hide a Task or state machine
    /// allocation behind a blocking read, so it fails the probe instead of being read.
    /// </summary>
    /// <typeparam name="T">Result type of the task.</typeparam>
    /// <param name="task">Task that must already have completed successfully.</param>
    /// <returns>The task's result.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="task"/> has not completed successfully.</exception>
    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The result is read only after IsCompletedSuccessfully; a pending task fails the probe instead of being read, which is what this helper asserts.")]
    public static T Completed<T>(ValueTask<T> task) =>
        task.IsCompletedSuccessfully
            ? task.GetAwaiter().GetResult()
            : throw new InvalidOperationException("The asynchronous operation did not complete synchronously.");
}

/// <summary>An error a domain layer widens into <see cref="Error"/>, without building one per call.</summary>
internal readonly record struct DomainError : IErrorConvertible<Error>
{
    public Error ToError() => F.Err;
}

/// <summary>A second error type, for the operations that change it.</summary>
/// <param name="Value">The code.</param>
internal readonly record struct Code(int Value);

internal readonly struct Inc : IValueFunction<int, int>
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Invoke(int value) => value + 1;
}

internal readonly struct IncLong : IValueFunction<int, long>
{
    public long Invoke(int value) => value + 1L;
}

internal readonly struct OkInc : IValueFunction<int, Result<int, Error>>
{
    public Result<int, Error> Invoke(int value) => Result<int, Error>.Ok(value + 1);
}

internal readonly struct FailInt : IValueFunction<int, Result<int, Error>>
{
    public Result<int, Error> Invoke(int value) => Result<int, Error>.Fail(F.Err);
}

internal readonly struct OkUnderThree : IValueFunction<int, Result<int, Error>>
{
    public Result<int, Error> Invoke(int value) => value < 3 ? Result<int, Error>.Ok(value) : Result<int, Error>.Fail(F.Err);
}

internal readonly struct OkLongInc : IValueFunction<int, Result<long, Error>>
{
    public Result<long, Error> Invoke(int value) => Result<long, Error>.Ok(value + 1L);
}

internal readonly struct SomeInc : IValueFunction<int, Option<int>>
{
    public Option<int> Invoke(int value) => Option<int>.Some(value + 1);
}

internal readonly struct ErrCode : IValueFunction<Error, int>
{
    public int Invoke(Error value) => value.NumericType;
}

internal readonly struct NoneZero : IValueFunction<Unit, int>
{
    public int Invoke(Unit value) => 0;
}

internal readonly struct RecoverZero : IValueFunction<Error, Result<int, Error>>
{
    public Result<int, Error> Invoke(Error value) => Result<int, Error>.Ok(0);
}

internal readonly struct Nop : IValueAction<int>
{
    public void Invoke(int value)
    {
    }
}

internal readonly struct NopError : IValueAction<Error>
{
    public void Invoke(Error value)
    {
    }
}

internal readonly struct VtInc : IValueFunction<int, ValueTask<long>>
{
    public ValueTask<long> Invoke(int value) => ValueTask.FromResult(value + 1L);
}

internal readonly struct TaskInc : IValueFunction<int, Task<long>>
{
    public Task<long> Invoke(int value) => F.Task43;
}

internal readonly struct VtOkInc : IValueFunction<int, ValueTask<Result<long, Error>>>
{
    public ValueTask<Result<long, Error>> Invoke(int value) => ValueTask.FromResult(F.OkLong);
}

internal readonly struct TaskOkInc : IValueFunction<int, Task<Result<long, Error>>>
{
    public Task<Result<long, Error>> Invoke(int value) => F.TaskOkLong;
}

internal readonly struct VtRecover : IValueFunction<Error, ValueTask<Result<int, Error>>>
{
    public ValueTask<Result<int, Error>> Invoke(Error value) => ValueTask.FromResult(Result<int, Error>.Ok(0));
}

internal readonly struct TaskRecover : IValueFunction<Error, Task<Result<int, Error>>>
{
    public Task<Result<int, Error>> Invoke(Error value) => F.TaskRecovered;
}

internal readonly struct IssueOf : IValueFunction<int, ValidationIssue>
{
    public ValidationIssue Invoke(int value) => F.Issues[value - 1];
}

internal readonly struct OkHttp : IValueFunction<int, Ok<int>>
{
    public Ok<int> Invoke(int value) => F.OkResult;
}

internal readonly struct ProblemMapper : IHttpResultMapper<Error, ProblemHttpResult>
{
    public ProblemHttpResult Map(in Error failure, HttpContext? httpContext) => F.Problem;
}

/// <summary>
/// Calls an interface member through a constrained generic, the way the library's own operators do, so the
/// measurement sees the interface dispatch rather than a direct call on the struct.
/// </summary>
internal static class Through
{
    public static int Function<TFunction>(TFunction function, int value)
        where TFunction : IValueFunction<int, int> => function.Invoke(value);

    public static int Action<TAction>(TAction action, int value)
        where TAction : IValueAction<int>
    {
        action.Invoke(value);
        return value;
    }

    public static ProblemHttpResult Mapper<TMapper>(TMapper mapper, Error error)
        where TMapper : IHttpResultMapper<Error, ProblemHttpResult> => mapper.Map(error, F.Http);

    public static Error Convert<TError>(TError error)
        where TError : IErrorConvertible<Error> => error.ToError();
}
