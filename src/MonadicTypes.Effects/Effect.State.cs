using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonadicTypes.Effects;

/// <summary>
/// The caller-state overloads: the callback receives the caller's state, so it can stay
/// <see langword="static"/> instead of capturing a closure
/// (<c language="text">docs/adr/0004-delegate-taking-operations-offer-caller-state-overloads.md</c>).
/// </summary>
public static partial class Effect
{
    /// <summary>Executes a synchronous effect and converts recoverable exceptions to failures, passing caller-owned state to the callback.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Config, LoadError&gt; config = Effect.Try(path, static p =&gt; Config.Read(p), static ex =&gt; LoadError.From(ex));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <param name="state">State passed unchanged to the callback.</param>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>The effect value or mapped failure.</returns>
    /// <remarks>
    /// Cancellation and fatal runtime exceptions propagate. Use the typed overload when cancellation
    /// or another normally excluded exception must be represented explicitly.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, TError> Try<TState, T, TError>(
        TState state,
        Func<TState, T> operation,
        Func<Exception, TError> mapException)
        where TError : notnull
    {
        try
        {
            return Result<T, TError>.Ok(operation(state));
        }
        catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
        {
            return Result<T, TError>.Fail(mapException(exception));
        }
    }

    /// <summary>Executes a synchronous effect and converts only the selected exception type, passing caller-owned state to the callback.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Config, LoadError&gt; config = Effect.Try(path, static p =&gt; Config.Read(p), static ex =&gt; LoadError.From(ex));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <typeparam name="TException">Exception type to convert.</typeparam>
    /// <param name="state">State passed unchanged to the callback.</param>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>The effect value or mapped failure.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, TError> Try<TState, T, TError, TException>(
        TState state,
        Func<TState, T> operation,
        Func<TException, TError> mapException)
        where TError : notnull
        where TException : Exception
    {
        try
        {
            return Result<T, TError>.Ok(operation(state));
        }
        catch (TException exception)
        {
            return Result<T, TError>.Fail(mapException(exception));
        }
    }

    /// <summary>Executes a ValueTask-producing effect and converts recoverable exceptions to failures, passing caller-owned state to the callback.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Config, LoadError&gt; config = await Effect.TryAsync(path, static p =&gt; Config.ReadAsync(p), static ex =&gt; LoadError.From(ex));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <param name="state">State passed unchanged to the callback.</param>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>An awaitable containing the effect value or mapped failure.</returns>
    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    public static ValueTask<Result<T, TError>> TryAsync<TState, T, TError>(
        TState state,
        Func<TState, ValueTask<T>> operation,
        Func<Exception, TError> mapException)
        where TError : notnull
    {
        try
        {
            ValueTask<T> pending = operation(state);
            return pending.IsCompletedSuccessfully
                ? ValueTask.FromResult(Result<T, TError>.Ok(pending.Result))
                : AwaitEffect(pending, mapException);
        }
        catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
        {
            return ValueTask.FromResult(Result<T, TError>.Fail(mapException(exception)));
        }
    }

    /// <summary>Executes a ValueTask-producing effect and converts only the selected exception type, passing caller-owned state to the callback.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Config, LoadError&gt; config = await Effect.TryAsync(path, static p =&gt; Config.ReadAsync(p), static ex =&gt; LoadError.From(ex));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="T">Effect value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <typeparam name="TException">Exception type to convert.</typeparam>
    /// <param name="state">State passed unchanged to the callback.</param>
    /// <param name="operation">Effect to execute exactly once.</param>
    /// <param name="mapException">Maps a caught exception to a failure.</param>
    /// <returns>An awaitable containing the effect value or mapped failure.</returns>
    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    public static ValueTask<Result<T, TError>> TryAsync<TState, T, TError, TException>(
        TState state,
        Func<TState, ValueTask<T>> operation,
        Func<TException, TError> mapException)
        where TError : notnull
        where TException : Exception
    {
        try
        {
            ValueTask<T> pending = operation(state);
            return pending.IsCompletedSuccessfully
                ? ValueTask.FromResult(Result<T, TError>.Ok(pending.Result))
                : AwaitEffect<T, TError, TException>(pending, mapException);
        }
        catch (TException exception)
        {
            return ValueTask.FromResult(Result<T, TError>.Fail(mapException(exception)));
        }
    }
}
