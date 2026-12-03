using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonadicTypes.Effects;

/// <summary>
/// The caller-state overloads: the callback receives the caller's state, so it can stay
/// <see langword="static"/> instead of capturing a closure
/// (<c language="text">docs/adr/0004-delegate-taking-operations-offer-caller-state-overloads.md</c>).
/// </summary>
public static partial class ResultEffectExtensions
{
    extension<T, TError>(in Result<T, TError> result) where TError : notnull
    {
        /// <summary>Maps success while converting recoverable callback exceptions to failures, passing caller-owned state to the callback.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Order, ParseError&gt; order = text.TryMap(culture, static (value, c) =&gt; Order.Parse(value, c), static ex =&gt; ParseError.From(ex));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Potentially throwing callback invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>The mapped success, original failure, or mapped exception failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult, TError> TryMap<TState, TResult>(
            TState state,
            Func<T, TState, TResult> map,
            Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return Result<TResult, TError>.Fail(result.Error);
            }

            try
            {
                return Result<TResult, TError>.Ok(map(result.Value, state));
            }
            catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
            {
                return Result<TResult, TError>.Fail(mapException(exception));
            }
        }

        /// <summary>Binds success while converting recoverable callback exceptions to failures, passing caller-owned state to the callback.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Order, ParseError&gt; order = text.TryBind(culture, static (value, c) =&gt; Order.TryParse(value, c), static ex =&gt; ParseError.From(ex));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Continuation success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Potentially throwing continuation invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>The continuation result, original failure, or mapped exception failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult, TError> TryBind<TState, TResult>(
            TState state,
            Func<T, TState, Result<TResult, TError>> bind,
            Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return Result<TResult, TError>.Fail(result.Error);
            }

            try
            {
                return bind(result.Value, state);
            }
            catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
            {
                return Result<TResult, TError>.Fail(mapException(exception));
            }
        }

        /// <summary>Runs a success side effect while converting recoverable callback exceptions to failures, passing caller-owned state to the callback.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Order, SaveError&gt; saved = order.TryTap(log, static (value, l) =&gt; l.Write(value), static ex =&gt; SaveError.From(ex));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="action">Potentially throwing action invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>The original result or a mapped exception failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> TryTap<TState>(
            TState state,
            Action<T, TState> action,
            Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return result;
            }

            try
            {
                action(result.Value, state);
                return result;
            }
            catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
            {
                return Result<T, TError>.Fail(mapException(exception));
            }
        }

        /// <summary>Maps success asynchronously while converting recoverable exceptions to failures, passing caller-owned state to the callback.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Receipt, SaveError&gt; receipt = await order.TryMapAsync(store, static (value, s) =&gt; s.SaveAsync(value), static ex =&gt; SaveError.From(ex));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Potentially throwing asynchronous callback invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>An awaitable containing the mapped success, original failure, or exception failure.</returns>
        [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
        [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
        [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
        public ValueTask<Result<TResult, TError>> TryMapAsync<TState, TResult>(
            TState state,
            Func<T, TState, ValueTask<TResult>> map,
            Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return ValueTask.FromResult(Result<TResult, TError>.Fail(result.Error));
            }

            try
            {
                ValueTask<TResult> pending = map(result.Value, state);
                return pending.IsCompletedSuccessfully
                    ? ValueTask.FromResult(Result<TResult, TError>.Ok(pending.Result))
                    : AwaitMap(pending, mapException);
            }
            catch (Exception exception) when (ExceptionFilter.IsRecoverable(exception))
            {
                return ValueTask.FromResult(Result<TResult, TError>.Fail(mapException(exception)));
            }
        }

        /// <summary>Runs an asynchronous success side effect and converts recoverable exceptions to failures, passing caller-owned state to the callback.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Order, SaveError&gt; saved = await order.TryTapAsync(store, static (value, s) =&gt; s.AuditAsync(value), static ex =&gt; SaveError.From(ex));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="action">Potentially throwing action invoked only for success.</param>
        /// <param name="mapException">Maps a caught exception to the result error type.</param>
        /// <returns>An awaitable containing the original result or mapped exception failure.</returns>
        [SuppressMessage("Performance", "CA1849:Call async methods when in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
        [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
        [SuppressMessage("Roslynator", "RCS1229:Use async/await when necessary", Justification = "A pending task is handed to a private async helper that applies the same exception handling, so nothing escapes the try; making this method async would allocate a state machine on the completed fast path (AGENTS.md, accepted paths allocate 0 B).")]
        public ValueTask<Result<T, TError>> TryTapAsync<TState>(
            TState state,
            Func<T, TState, ValueTask> action,
            Func<Exception, TError> mapException)
        {
            if (result.IsFailure)
            {
                return ValueTask.FromResult(result);
            }

            try
            {
                ValueTask pending = action(result.Value, state);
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
}
