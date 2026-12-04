using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonadicTypes.Effects;

/// <summary>Executes explicitly fallible effects and converts selected exceptions into result failures.</summary>
/// <example>
/// <code language="csharp">
/// Result&lt;Config, ReadError&gt; config = Effect.Try(ReadConfig, ReadError.FromException);
/// </code>
/// </example>
public static partial class Effect
{
    /// <summary>Executes a synchronous effect and converts recoverable exceptions to failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Config, ReadError&gt; config = Effect.Try(ReadConfig, ReadError.FromException);
    /// </code>
    /// </example>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>The effect value or mapped failure.</returns>
    /// <remarks>
    /// Cancellation and fatal runtime exceptions propagate. Use the typed overload when cancellation
    /// or another normally excluded exception must be represented explicitly.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, TError> Try<T, TError>(
        Func<T> operation,
        Func<Exception, TError> mapException)
        where TError : notnull
    {
        try
        {
            return Result<T, TError>.Ok(operation());
        }
        catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
        {
            return Result<T, TError>.Fail(mapException(exception));
        }
    }

    /// <summary>Executes a synchronous effect and converts only the selected exception type.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Config, ReadError&gt; config = Effect.Try(ReadConfig, static (IOException exception) =&gt; ReadError.FromException(exception));
    /// </code>
    /// </example>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <typeparam name="TException">Exception type to convert.</typeparam>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>The effect value or mapped failure.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, TError> Try<T, TError, TException>(
        Func<T> operation,
        Func<TException, TError> mapException)
        where TError : notnull
        where TException : Exception
    {
        try
        {
            return Result<T, TError>.Ok(operation());
        }
        catch (TException exception)
        {
            return Result<T, TError>.Fail(mapException(exception));
        }
    }

    /// <summary>Executes a ValueTask-producing effect and converts recoverable exceptions to failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LoadError&gt; user = await Effect.TryAsync(LoadUserAsync, LoadError.FromException);
    /// </code>
    /// </example>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>An awaitable containing the effect value or mapped failure.</returns>
    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    public static ValueTask<Result<T, TError>> TryAsync<T, TError>(
        Func<ValueTask<T>> operation,
        Func<Exception, TError> mapException)
        where TError : notnull
    {
        try
        {
            ValueTask<T> pending = operation();
            return pending.IsCompletedSuccessfully
                ? ValueTask.FromResult(Result<T, TError>.Ok(pending.Result))
                : AwaitEffect(pending, mapException);
        }
        catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
        {
            return ValueTask.FromResult(Result<T, TError>.Fail(mapException(exception)));
        }
    }

    /// <summary>Executes a ValueTask-producing effect and converts only the selected exception type.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LoadError&gt; user = await Effect.TryAsync(LoadUserAsync, static (HttpRequestException exception) =&gt; LoadError.FromException(exception));
    /// </code>
    /// </example>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <typeparam name="TException">Exception type to convert.</typeparam>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>An awaitable containing the effect value or mapped failure.</returns>
    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    public static ValueTask<Result<T, TError>> TryAsync<T, TError, TException>(
        Func<ValueTask<T>> operation,
        Func<TException, TError> mapException)
        where TError : notnull
        where TException : Exception
    {
        try
        {
            ValueTask<T> pending = operation();
            return pending.IsCompletedSuccessfully
                ? ValueTask.FromResult(Result<T, TError>.Ok(pending.Result))
                : AwaitEffect<T, TError, TException>(pending, mapException);
        }
        catch (TException exception)
        {
            return ValueTask.FromResult(Result<T, TError>.Fail(mapException(exception)));
        }
    }

    /// <summary>Executes a Task-producing effect and converts recoverable exceptions to failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LoadError&gt; user = await Effect.TryTaskAsync(LoadUserTaskAsync, LoadError.FromException);
    /// </code>
    /// </example>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>An awaitable containing the effect value or mapped failure.</returns>
    [SuppressMessage("Performance", "CA1849:Call async methods when in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("ApiDesign", "RS0030:Do not use banned APIs", Justification = "Task<T>.Result is read only after IsCompletedSuccessfully, so it never blocks; the synchronous read is the completed fast path that keeps a finished effect from allocating.")]
    public static ValueTask<Result<T, TError>> TryTaskAsync<T, TError>(
        Func<Task<T>> operation,
        Func<Exception, TError> mapException)
        where TError : notnull
    {
        try
        {
            Task<T> pending = operation();
            return pending.IsCompletedSuccessfully
                ? ValueTask.FromResult(Result<T, TError>.Ok(pending.Result))
                : AwaitEffect(new ValueTask<T>(pending), mapException);
        }
        catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
        {
            return ValueTask.FromResult(Result<T, TError>.Fail(mapException(exception)));
        }
    }

    /// <summary>Executes a Task effect with caller-owned state and converts recoverable exceptions.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LoadError&gt; user = await Effect.TryTaskAsync(userId, static id =&gt; LoadUserTaskAsync(id), LoadError.FromException);
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state passed to the operation.</typeparam>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="operation"/>.</param>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>An awaitable containing the effect value or mapped failure.</returns>
    [SuppressMessage("Performance", "CA1849:Call async methods when in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("ApiDesign", "RS0030:Do not use banned APIs", Justification = "Task<T>.Result is read only after IsCompletedSuccessfully, so it never blocks; the synchronous read is the completed fast path that keeps a finished effect from allocating.")]
    public static ValueTask<Result<T, TError>> TryTaskAsync<TState, T, TError>(
        TState state,
        Func<TState, Task<T>> operation,
        Func<Exception, TError> mapException)
        where TError : notnull
    {
        try
        {
            Task<T> pending = operation(state);
            return pending.IsCompletedSuccessfully
                ? ValueTask.FromResult(Result<T, TError>.Ok(pending.Result))
                : AwaitEffect(new ValueTask<T>(pending), mapException);
        }
        catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
        {
            return ValueTask.FromResult(Result<T, TError>.Fail(mapException(exception)));
        }
    }

    /// <summary>Executes a Task-producing effect and converts only the selected exception type.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LoadError&gt; user = await Effect.TryTaskAsync(LoadUserTaskAsync, static (HttpRequestException exception) =&gt; LoadError.FromException(exception));
    /// </code>
    /// </example>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <typeparam name="TException">Exception type to convert.</typeparam>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>An awaitable containing the effect value or mapped failure.</returns>
    [SuppressMessage("Performance", "CA1849:Call async methods when in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("ApiDesign", "RS0030:Do not use banned APIs", Justification = "Task<T>.Result is read only after IsCompletedSuccessfully, so it never blocks; the synchronous read is the completed fast path that keeps a finished effect from allocating.")]
    public static ValueTask<Result<T, TError>> TryTaskAsync<T, TError, TException>(
        Func<Task<T>> operation,
        Func<TException, TError> mapException)
        where TError : notnull
        where TException : Exception
    {
        try
        {
            Task<T> pending = operation();
            return pending.IsCompletedSuccessfully
                ? ValueTask.FromResult(Result<T, TError>.Ok(pending.Result))
                : AwaitEffect<T, TError, TException>(new ValueTask<T>(pending), mapException);
        }
        catch (TException exception)
        {
            return ValueTask.FromResult(Result<T, TError>.Fail(mapException(exception)));
        }
    }

    /// <summary>Executes a Task effect with caller-owned state and converts one exception type.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LoadError&gt; user = await Effect.TryTaskAsync(userId, static id =&gt; LoadUserTaskAsync(id), static (HttpRequestException exception) =&gt; LoadError.FromException(exception));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state passed to the operation.</typeparam>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <typeparam name="TException">Exception type to convert.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="operation"/>.</param>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>An awaitable containing the effect value or mapped failure.</returns>
    [SuppressMessage("Performance", "CA1849:Call async methods when in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("ApiDesign", "RS0030:Do not use banned APIs", Justification = "Task<T>.Result is read only after IsCompletedSuccessfully, so it never blocks; the synchronous read is the completed fast path that keeps a finished effect from allocating.")]
    public static ValueTask<Result<T, TError>> TryTaskAsync<TState, T, TError, TException>(
        TState state,
        Func<TState, Task<T>> operation,
        Func<TException, TError> mapException)
        where TError : notnull
        where TException : Exception
    {
        try
        {
            Task<T> pending = operation(state);
            return pending.IsCompletedSuccessfully
                ? ValueTask.FromResult(Result<T, TError>.Ok(pending.Result))
                : AwaitEffect<T, TError, TException>(new ValueTask<T>(pending), mapException);
        }
        catch (TException exception)
        {
            return ValueTask.FromResult(Result<T, TError>.Fail(mapException(exception)));
        }
    }

    private static async ValueTask<Result<T, TError>> AwaitEffect<T, TError>(
        ValueTask<T> pending,
        Func<Exception, TError> mapException)
        where TError : notnull
    {
        try
        {
            return Result<T, TError>.Ok(await pending.ConfigureAwait(false));
        }
        catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
        {
            return Result<T, TError>.Fail(mapException(exception));
        }
    }

    private static async ValueTask<Result<T, TError>> AwaitEffect<T, TError, TException>(
        ValueTask<T> pending,
        Func<TException, TError> mapException)
        where TError : notnull
        where TException : Exception
    {
        try
        {
            return Result<T, TError>.Ok(await pending.ConfigureAwait(false));
        }
        catch (TException exception)
        {
            return Result<T, TError>.Fail(mapException(exception));
        }
    }
}
