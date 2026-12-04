using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes.Async.Tests;

/// <summary>
/// Each asynchronous caller-state overload passes the caller's state to its callback, on every receiver
/// (<see cref="Result{T, E}"/>, a completed or pending <see cref="ValueTask{TResult}"/>, and a
/// <see cref="Task{TResult}"/>), and leaves the inactive case untouched.
/// </summary>
public sealed class CallerStateOverloadTests
{
    private const int Offset = 10;

    private static readonly Result<int, string> Success = Result<int, string>.Ok(2);
    private static readonly Result<int, string> Failure = Result<int, string>.Fail("missing");

    public static TheoryData<string> Receivers() => ["result", "completed", "pending", "task"];

    [Theory]
    [MemberData(nameof(Receivers))]
    public async Task MapAsync_PassesState(string receiver)
    {
        Assert.Equal(12, (await Run(receiver, Success, static r => r.MapAsync(Offset, static (v, o) => ValueTask.FromResult(v + o)), static p => p.MapAsync(Offset, static (v, o) => ValueTask.FromResult(v + o)), static t => t.MapAsync(Offset, static (v, o) => ValueTask.FromResult(v + o)))).Value);
        Assert.Equal("missing", (await Run(receiver, Failure, static r => r.MapAsync(Offset, static (v, o) => ValueTask.FromResult(v + o)), static p => p.MapAsync(Offset, static (v, o) => ValueTask.FromResult(v + o)), static t => t.MapAsync(Offset, static (v, o) => ValueTask.FromResult(v + o)))).Error);
    }

    [Theory]
    [MemberData(nameof(Receivers))]
    public async Task MapTaskAsync_PassesState(string receiver) =>
        Assert.Equal(12, (await Run(receiver, Success, static r => r.MapTaskAsync(Offset, static (v, o) => Task.FromResult(v + o)), static p => p.MapTaskAsync(Offset, static (v, o) => Task.FromResult(v + o)), static t => t.MapTaskAsync(Offset, static (v, o) => Task.FromResult(v + o)))).Value);

    [Theory]
    [MemberData(nameof(Receivers))]
    public async Task BindAsync_PassesState(string receiver) =>
        Assert.Equal(12, (await Run(receiver, Success, static r => r.BindAsync(Offset, static (v, o) => ValueTask.FromResult(Result<int, string>.Ok(v + o))), static p => p.BindAsync(Offset, static (v, o) => ValueTask.FromResult(Result<int, string>.Ok(v + o))), static t => t.BindAsync(Offset, static (v, o) => ValueTask.FromResult(Result<int, string>.Ok(v + o))))).Value);

    [Theory]
    [MemberData(nameof(Receivers))]
    public async Task BindTaskAsync_PassesState(string receiver) =>
        Assert.Equal(12, (await Run(receiver, Success, static r => r.BindTaskAsync(Offset, static (v, o) => Task.FromResult(Result<int, string>.Ok(v + o))), static p => p.BindTaskAsync(Offset, static (v, o) => Task.FromResult(Result<int, string>.Ok(v + o))), static t => t.BindTaskAsync(Offset, static (v, o) => Task.FromResult(Result<int, string>.Ok(v + o))))).Value);

    [Theory]
    [MemberData(nameof(Receivers))]
    public async Task BindErrorAsync_PassesStateToTheFailureOnly(string receiver)
    {
        Assert.Equal(17, (await Run(receiver, Failure, static r => r.BindErrorAsync(Offset, static (e, o) => ValueTask.FromResult(Result<int, int>.Fail(e.Length + o))), static p => p.BindErrorAsync(Offset, static (e, o) => ValueTask.FromResult(Result<int, int>.Fail(e.Length + o))), static t => t.BindErrorAsync(Offset, static (e, o) => ValueTask.FromResult(Result<int, int>.Fail(e.Length + o))))).Error);
        Assert.Equal(2, (await Run(receiver, Success, static r => r.BindErrorAsync(Offset, static (e, o) => ValueTask.FromResult(Result<int, int>.Fail(e.Length + o))), static p => p.BindErrorAsync(Offset, static (e, o) => ValueTask.FromResult(Result<int, int>.Fail(e.Length + o))), static t => t.BindErrorAsync(Offset, static (e, o) => ValueTask.FromResult(Result<int, int>.Fail(e.Length + o))))).Value);
    }

    [Theory]
    [MemberData(nameof(Receivers))]
    public async Task BindErrorTaskAsync_PassesStateToTheFailureOnly(string receiver) =>
        Assert.Equal(17, (await Run(receiver, Failure, static r => r.BindErrorTaskAsync(Offset, static (e, o) => Task.FromResult(Result<int, int>.Fail(e.Length + o))), static p => p.BindErrorTaskAsync(Offset, static (e, o) => Task.FromResult(Result<int, int>.Fail(e.Length + o))), static t => t.BindErrorTaskAsync(Offset, static (e, o) => Task.FromResult(Result<int, int>.Fail(e.Length + o))))).Error);

    [Theory]
    [MemberData(nameof(PendingReceivers))]
    public async Task Map_Bind_BindError_PassState(string receiver)
    {
        Assert.Equal(12, (await RunPending(receiver, Success, static p => p.Map(Offset, static (v, o) => v + o), static t => t.Map(Offset, static (v, o) => v + o))).Value);
        Assert.Equal(12, (await RunPending(receiver, Success, static p => p.Bind(Offset, static (v, o) => Result<int, string>.Ok(v + o)), static t => t.Bind(Offset, static (v, o) => Result<int, string>.Ok(v + o)))).Value);
        Assert.Equal(17, (await RunPending(receiver, Failure, static p => p.BindError(Offset, static (e, o) => Result<int, int>.Fail(e.Length + o)), static t => t.BindError(Offset, static (e, o) => Result<int, int>.Fail(e.Length + o)))).Error);
        Assert.Equal("missing", (await RunPending(receiver, Failure, static p => p.Map(Offset, static (v, o) => v + o), static t => t.Map(Offset, static (v, o) => v + o))).Error);
    }

    public static TheoryData<string> PendingReceivers() => ["completed", "pending", "task"];

    [SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly", Justification = "Each ValueTask is handed straight to the delegate under test, which consumes it once; the rule cannot see through a delegate invocation.")]
    private static ValueTask<Result<TR, TE>> Run<TR, TE>(
        string receiver,
        Result<int, string> source,
        Func<Result<int, string>, ValueTask<Result<TR, TE>>> onResult,
        Func<ValueTask<Result<int, string>>, ValueTask<Result<TR, TE>>> onValueTask,
        Func<Task<Result<int, string>>, ValueTask<Result<TR, TE>>> onTask)
        where TE : notnull => receiver switch
        {
            "result" => onResult(source),
            "task" => onTask(Task.FromResult(source)),
            _ => onValueTask(Source(receiver, source)),
        };

    [SuppressMessage("Reliability", "CA2012:Use ValueTasks correctly", Justification = "Each ValueTask is handed straight to the delegate under test, which consumes it once; the rule cannot see through a delegate invocation.")]
    private static ValueTask<Result<TR, TE>> RunPending<TR, TE>(
        string receiver,
        Result<int, string> source,
        Func<ValueTask<Result<int, string>>, ValueTask<Result<TR, TE>>> onValueTask,
        Func<Task<Result<int, string>>, ValueTask<Result<TR, TE>>> onTask)
        where TE : notnull => string.Equals(receiver, "task", StringComparison.Ordinal)
            ? onTask(Task.FromResult(source))
            : onValueTask(Source(receiver, source));

    private static ValueTask<Result<int, string>> Source(string receiver, Result<int, string> source) =>
        string.Equals(receiver, "pending", StringComparison.Ordinal) ? Later(source) : ValueTask.FromResult(source);

    private static async ValueTask<Result<int, string>> Later(Result<int, string> source)
    {
        await Task.Yield();
        return source;
    }
}
