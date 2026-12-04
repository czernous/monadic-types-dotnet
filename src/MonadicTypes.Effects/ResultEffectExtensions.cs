using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonadicTypes.Effects;

/// <summary>Provides explicit exception-catching composition for result pipelines.</summary>
/// <example>
/// <code language="csharp">
/// Result&lt;Config, ReadError&gt; parsed = text.TryMap(ParseConfig, ReadError.FromException);
/// </code>
/// </example>
public static partial class ResultEffectExtensions
{
    /// <summary>Composes exception-catching continuations over a result.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <typeparam name="TError">Error type.</typeparam>
    /// <param name="result">Result to compose.</param>
    extension<T, TError>(in Result<T, TError> result) where TError : notnull
    {
        /// <summary>Maps success while converting recoverable callback exceptions to failures.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Config, ReadError&gt; parsed = text.TryMap(ParseConfig, ReadError.FromException);
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="map">Potentially throwing callback invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>The mapped success, original failure, or mapped exception failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult, TError> TryMap<TResult>(
            Func<T, TResult> map,
            Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return Result<TResult, TError>.Fail(result.Error);
            }

            try
            {
                return Result<TResult, TError>.Ok(map(result.Value));
            }
            catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
            {
                return Result<TResult, TError>.Fail(mapException(exception));
            }
        }

        /// <summary>Binds success while converting recoverable callback exceptions to failures.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LoadError&gt; loaded = id.TryBind(LoadUser, LoadError.FromException);
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Continuation success type.</typeparam>
        /// <param name="bind">Potentially throwing continuation invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>The continuation result, original failure, or mapped exception failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult, TError> TryBind<TResult>(
            Func<T, Result<TResult, TError>> bind,
            Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return Result<TResult, TError>.Fail(result.Error);
            }

            try
            {
                return bind(result.Value);
            }
            catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
            {
                return Result<TResult, TError>.Fail(mapException(exception));
            }
        }

        /// <summary>Runs a success side effect while converting recoverable callback exceptions to failures.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LoadError&gt; observed = result.TryTap(Audit, LoadError.FromException);
        /// </code>
        /// </example>
        /// <param name="action">Potentially throwing action invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>The original result or a mapped exception failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> TryTap(Action<T> action, Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return result;
            }

            try
            {
                action(result.Value);
                return result;
            }
            catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
            {
                return Result<T, TError>.Fail(mapException(exception));
            }
        }

        /// <summary>Maps success asynchronously while converting recoverable exceptions to failures.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;UserDto, LoadError&gt; mapped = await result.TryMapAsync(LoadDtoAsync, LoadError.FromException);
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="map">Potentially throwing asynchronous callback invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>An awaitable containing the mapped success, original failure, or exception failure.</returns>
        [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
        [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
        [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
        public ValueTask<Result<TResult, TError>> TryMapAsync<TResult>(
            Func<T, ValueTask<TResult>> map,
            Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return ValueTask.FromResult(Result<TResult, TError>.Fail(result.Error));
            }

            try
            {
                ValueTask<TResult> pending = map(result.Value);
                return pending.IsCompletedSuccessfully
                    ? ValueTask.FromResult(Result<TResult, TError>.Ok(pending.Result))
                    : AwaitMap(pending, mapException);
            }
            catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
            {
                return ValueTask.FromResult(Result<TResult, TError>.Fail(mapException(exception)));
            }
        }

        /// <summary>Runs an asynchronous success side effect and converts recoverable exceptions to failures.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LoadError&gt; observed = await result.TryTapAsync(AuditAsync, LoadError.FromException);
        /// </code>
        /// </example>
        /// <param name="action">Potentially throwing action invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>An awaitable containing the original result or mapped exception failure.</returns>
        [SuppressMessage("Performance", "CA1849:Call async methods when in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
        [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
        [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
        public ValueTask<Result<T, TError>> TryTapAsync(
            Func<T, ValueTask> action,
            Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return ValueTask.FromResult(result);
            }

            try
            {
                ValueTask pending = action(result.Value);
                if (pending.IsCompletedSuccessfully)
                {
                    pending.GetAwaiter().GetResult();
                    return ValueTask.FromResult(result);
                }

                return AwaitTap(result, pending, mapException);
            }
            catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
            {
                return ValueTask.FromResult(Result<T, TError>.Fail(mapException(exception)));
            }
        }
    }

    private static async ValueTask<Result<TResult, TError>> AwaitMap<TResult, TError>(
        ValueTask<TResult> pending,
        Func<Exception, TError> mapException)
        where TError : notnull
    {
        try
        {
            return Result<TResult, TError>.Ok(await pending.ConfigureAwait(false));
        }
        catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
        {
            return Result<TResult, TError>.Fail(mapException(exception));
        }
    }

    private static async ValueTask<Result<T, TError>> AwaitTap<T, TError>(
        Result<T, TError> result,
        ValueTask pending,
        Func<Exception, TError> mapException)
        where TError : notnull
    {
        try
        {
            await pending.ConfigureAwait(false);
            return result;
        }
        catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
        {
            return Result<T, TError>.Fail(mapException(exception));
        }
    }
}
