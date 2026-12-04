using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonadicTypes.Async;

/// <summary>
/// The caller-state overloads: each callback receives the caller's state as its last argument, so it can stay
/// <see langword="static"/> instead of capturing a closure
/// (<c language="text">docs/adr/0004-delegate-taking-operations-offer-caller-state-overloads.md</c>).
/// </summary>
public static partial class AsyncResultExtensions
{
    extension<T, TError>(in Result<T, TError> result) where TError : notnull
    {

        /// <summary>Maps a successful value through an asynchronous callback that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;UserDto, LoadError&gt; mapped = await result.MapAsync(culture, static (user, c) =&gt; LoadDtoAsync(user, c));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>An awaitable result containing the continuation's outcome or the propagated case.</returns>
        public ValueTask<Result<TResult, TError>> MapAsync<TState, TResult>(
            TState state,
            Func<T, TState, ValueTask<TResult>> map) =>
            result.MapAsync(new ValueFunction<T, ValueTask<TResult>, StateFunction<T, TState, ValueTask<TResult>>>(new StateFunction<T, TState, ValueTask<TResult>>(state, map)));


        /// <summary>Maps a successful value through a Task-returning callback that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;UserDto, LoadError&gt; mapped = await result.MapTaskAsync(culture, static (user, c) =&gt; LoadDtoTaskAsync(user, c));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>An awaitable result containing the continuation's outcome or the propagated case.</returns>
        public ValueTask<Result<TResult, TError>> MapTaskAsync<TState, TResult>(
            TState state,
            Func<T, TState, Task<TResult>> map) =>
            result.MapTaskAsync(new ValueFunction<T, Task<TResult>, StateFunction<T, TState, Task<TResult>>>(new StateFunction<T, TState, Task<TResult>>(state, map)));


        /// <summary>Binds a successful value through an asynchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Account, LoadError&gt; account = await result.BindAsync(store, static (user, s) =&gt; s.LoadAccountAsync(user));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>An awaitable result containing the continuation's outcome or the propagated case.</returns>
        public ValueTask<Result<TResult, TError>> BindAsync<TState, TResult>(
            TState state,
            Func<T, TState, ValueTask<Result<TResult, TError>>> bind) =>
            result.BindAsync(new ValueFunction<T, ValueTask<Result<TResult, TError>>, StateFunction<T, TState, ValueTask<Result<TResult, TError>>>>(new StateFunction<T, TState, ValueTask<Result<TResult, TError>>>(state, bind)));


        /// <summary>Binds a successful value through a Task-returning continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Account, LoadError&gt; account = await result.BindTaskAsync(store, static (user, s) =&gt; s.LoadAccountTaskAsync(user));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>An awaitable result containing the continuation's outcome or the propagated case.</returns>
        public ValueTask<Result<TResult, TError>> BindTaskAsync<TState, TResult>(
            TState state,
            Func<T, TState, Task<Result<TResult, TError>>> bind) =>
            result.BindTaskAsync(new ValueFunction<T, Task<Result<TResult, TError>>, StateFunction<T, TState, Task<Result<TResult, TError>>>>(new StateFunction<T, TState, Task<Result<TResult, TError>>>(state, bind)));


        /// <summary>Binds a failure through an asynchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, FinalError&gt; recovered = await result.BindErrorAsync(retry, static (error, r) =&gt; r.RunAsync(error));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TNextError">Continuation error type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>An awaitable result containing the continuation's outcome or the propagated case.</returns>
        public ValueTask<Result<T, TNextError>> BindErrorAsync<TState, TNextError>(
            TState state,
            Func<TError, TState, ValueTask<Result<T, TNextError>>> bind)
            where TNextError : notnull =>
            result.BindErrorAsync(new ValueFunction<TError, ValueTask<Result<T, TNextError>>, StateFunction<TError, TState, ValueTask<Result<T, TNextError>>>>(new StateFunction<TError, TState, ValueTask<Result<T, TNextError>>>(state, bind)));


        /// <summary>Binds a failure through a Task-returning continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, FinalError&gt; recovered = await result.BindErrorTaskAsync(retry, static (error, r) =&gt; r.RunTaskAsync(error));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TNextError">Continuation error type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>An awaitable result containing the continuation's outcome or the propagated case.</returns>
        public ValueTask<Result<T, TNextError>> BindErrorTaskAsync<TState, TNextError>(
            TState state,
            Func<TError, TState, Task<Result<T, TNextError>>> bind)
            where TNextError : notnull =>
            result.BindErrorTaskAsync(new ValueFunction<TError, Task<Result<T, TNextError>>, StateFunction<TError, TState, Task<Result<T, TNextError>>>>(new StateFunction<TError, TState, Task<Result<T, TNextError>>>(state, bind)));

    }

    extension<T, TError>(in ValueTask<Result<T, TError>> source) where TError : notnull
    {

        /// <summary>Maps a completed or pending result through a synchronous callback that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;int, LoadError&gt; id = await pending.Map(offset, static (user, o) =&gt; user.Id + o);
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A single-consumption awaitable containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> Map<TState, TResult>(
            TState state,
            Func<T, TState, TResult> map) =>
            MapSource(source, state, map);


        /// <summary>Binds a completed or pending result through a synchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Account, LoadError&gt; account = await pending.Bind(store, static (user, s) =&gt; s.LoadAccount(user));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A single-consumption awaitable containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> Bind<TState, TResult>(
            TState state,
            Func<T, TState, Result<TResult, TError>> bind) =>
            BindSource(source, state, bind);


        /// <summary>Binds a completed or pending failure through a synchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, FinalError&gt; recovered = await pending.BindError(retry, static (error, r) =&gt; r.Run(error));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TNextError">Continuation error type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A single-consumption awaitable containing the resulting value.</returns>
        public ValueTask<Result<T, TNextError>> BindError<TState, TNextError>(
            TState state,
            Func<TError, TState, Result<T, TNextError>> bind)
            where TNextError : notnull =>
            BindErrorSource(source, state, bind);


        /// <summary>Maps a completed or pending result through an asynchronous callback that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;UserDto, LoadError&gt; mapped = await pending.MapAsync(culture, static (user, c) =&gt; LoadDtoAsync(user, c));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A single-consumption awaitable containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> MapAsync<TState, TResult>(
            TState state,
            Func<T, TState, ValueTask<TResult>> map) =>
            source.MapAsync(new ValueFunction<T, ValueTask<TResult>, StateFunction<T, TState, ValueTask<TResult>>>(new StateFunction<T, TState, ValueTask<TResult>>(state, map)));


        /// <summary>Maps a completed or pending result through a Task-returning callback that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;UserDto, LoadError&gt; mapped = await pending.MapTaskAsync(culture, static (user, c) =&gt; LoadDtoTaskAsync(user, c));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A single-consumption awaitable containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> MapTaskAsync<TState, TResult>(
            TState state,
            Func<T, TState, Task<TResult>> map) =>
            source.MapTaskAsync(new ValueFunction<T, Task<TResult>, StateFunction<T, TState, Task<TResult>>>(new StateFunction<T, TState, Task<TResult>>(state, map)));


        /// <summary>Binds a completed or pending result through an asynchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Account, LoadError&gt; account = await pending.BindAsync(store, static (user, s) =&gt; s.LoadAccountAsync(user));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A single-consumption awaitable containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> BindAsync<TState, TResult>(
            TState state,
            Func<T, TState, ValueTask<Result<TResult, TError>>> bind) =>
            source.BindAsync(new ValueFunction<T, ValueTask<Result<TResult, TError>>, StateFunction<T, TState, ValueTask<Result<TResult, TError>>>>(new StateFunction<T, TState, ValueTask<Result<TResult, TError>>>(state, bind)));


        /// <summary>Binds a completed or pending result through a Task-returning continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Account, LoadError&gt; account = await pending.BindTaskAsync(store, static (user, s) =&gt; s.LoadAccountTaskAsync(user));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A single-consumption awaitable containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> BindTaskAsync<TState, TResult>(
            TState state,
            Func<T, TState, Task<Result<TResult, TError>>> bind) =>
            source.BindTaskAsync(new ValueFunction<T, Task<Result<TResult, TError>>, StateFunction<T, TState, Task<Result<TResult, TError>>>>(new StateFunction<T, TState, Task<Result<TResult, TError>>>(state, bind)));


        /// <summary>Binds a completed or pending failure through an asynchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, FinalError&gt; recovered = await pending.BindErrorAsync(retry, static (error, r) =&gt; r.RunAsync(error));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TNextError">Continuation error type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A single-consumption awaitable containing the resulting value.</returns>
        public ValueTask<Result<T, TNextError>> BindErrorAsync<TState, TNextError>(
            TState state,
            Func<TError, TState, ValueTask<Result<T, TNextError>>> bind)
            where TNextError : notnull =>
            source.BindErrorAsync(new ValueFunction<TError, ValueTask<Result<T, TNextError>>, StateFunction<TError, TState, ValueTask<Result<T, TNextError>>>>(new StateFunction<TError, TState, ValueTask<Result<T, TNextError>>>(state, bind)));


        /// <summary>Binds a completed or pending failure through a Task-returning continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, FinalError&gt; recovered = await pending.BindErrorTaskAsync(retry, static (error, r) =&gt; r.RunTaskAsync(error));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TNextError">Continuation error type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A single-consumption awaitable containing the resulting value.</returns>
        public ValueTask<Result<T, TNextError>> BindErrorTaskAsync<TState, TNextError>(
            TState state,
            Func<TError, TState, Task<Result<T, TNextError>>> bind)
            where TNextError : notnull =>
            source.BindErrorTaskAsync(new ValueFunction<TError, Task<Result<T, TNextError>>, StateFunction<TError, TState, Task<Result<T, TNextError>>>>(new StateFunction<TError, TState, Task<Result<T, TNextError>>>(state, bind)));

    }

    extension<T, TError>(Task<Result<T, TError>> source) where TError : notnull
    {

        /// <summary>Maps a Task-backed result through a synchronous callback that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;int, LoadError&gt; id = await task.Map(offset, static (user, o) =&gt; user.Id + o);
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A ValueTask-backed pipeline containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> Map<TState, TResult>(
            TState state,
            Func<T, TState, TResult> map) =>
            MapSource(new ValueTask<Result<T, TError>>(source), state, map);


        /// <summary>Binds a Task-backed result through a synchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Account, LoadError&gt; account = await task.Bind(store, static (user, s) =&gt; s.LoadAccount(user));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A ValueTask-backed pipeline containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> Bind<TState, TResult>(
            TState state,
            Func<T, TState, Result<TResult, TError>> bind) =>
            BindSource(new ValueTask<Result<T, TError>>(source), state, bind);


        /// <summary>Binds a Task-backed failure through a synchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, FinalError&gt; recovered = await task.BindError(retry, static (error, r) =&gt; r.Run(error));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TNextError">Continuation error type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A ValueTask-backed pipeline containing the resulting value.</returns>
        public ValueTask<Result<T, TNextError>> BindError<TState, TNextError>(
            TState state,
            Func<TError, TState, Result<T, TNextError>> bind)
            where TNextError : notnull =>
            BindErrorSource(new ValueTask<Result<T, TError>>(source), state, bind);


        /// <summary>Maps a Task-backed result through an asynchronous callback that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;UserDto, LoadError&gt; mapped = await task.MapAsync(culture, static (user, c) =&gt; LoadDtoAsync(user, c));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A ValueTask-backed pipeline containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> MapAsync<TState, TResult>(
            TState state,
            Func<T, TState, ValueTask<TResult>> map) =>
            source.MapAsync(new ValueFunction<T, ValueTask<TResult>, StateFunction<T, TState, ValueTask<TResult>>>(new StateFunction<T, TState, ValueTask<TResult>>(state, map)));


        /// <summary>Maps a Task-backed result through a Task-returning callback that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;UserDto, LoadError&gt; mapped = await task.MapTaskAsync(culture, static (user, c) =&gt; LoadDtoTaskAsync(user, c));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="map">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A ValueTask-backed pipeline containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> MapTaskAsync<TState, TResult>(
            TState state,
            Func<T, TState, Task<TResult>> map) =>
            source.MapTaskAsync(new ValueFunction<T, Task<TResult>, StateFunction<T, TState, Task<TResult>>>(new StateFunction<T, TState, Task<TResult>>(state, map)));


        /// <summary>Binds a Task-backed result through an asynchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Account, LoadError&gt; account = await task.BindAsync(store, static (user, s) =&gt; s.LoadAccountAsync(user));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A ValueTask-backed pipeline containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> BindAsync<TState, TResult>(
            TState state,
            Func<T, TState, ValueTask<Result<TResult, TError>>> bind) =>
            source.BindAsync(new ValueFunction<T, ValueTask<Result<TResult, TError>>, StateFunction<T, TState, ValueTask<Result<TResult, TError>>>>(new StateFunction<T, TState, ValueTask<Result<TResult, TError>>>(state, bind)));


        /// <summary>Binds a Task-backed result through a Task-returning continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Account, LoadError&gt; account = await task.BindTaskAsync(store, static (user, s) =&gt; s.LoadAccountTaskAsync(user));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A ValueTask-backed pipeline containing the resulting value.</returns>
        public ValueTask<Result<TResult, TError>> BindTaskAsync<TState, TResult>(
            TState state,
            Func<T, TState, Task<Result<TResult, TError>>> bind) =>
            source.BindTaskAsync(new ValueFunction<T, Task<Result<TResult, TError>>, StateFunction<T, TState, Task<Result<TResult, TError>>>>(new StateFunction<T, TState, Task<Result<TResult, TError>>>(state, bind)));


        /// <summary>Binds a Task-backed failure through an asynchronous continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, FinalError&gt; recovered = await task.BindErrorAsync(retry, static (error, r) =&gt; r.RunAsync(error));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TNextError">Continuation error type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A ValueTask-backed pipeline containing the resulting value.</returns>
        public ValueTask<Result<T, TNextError>> BindErrorAsync<TState, TNextError>(
            TState state,
            Func<TError, TState, ValueTask<Result<T, TNextError>>> bind)
            where TNextError : notnull =>
            source.BindErrorAsync(new ValueFunction<TError, ValueTask<Result<T, TNextError>>, StateFunction<TError, TState, ValueTask<Result<T, TNextError>>>>(new StateFunction<TError, TState, ValueTask<Result<T, TNextError>>>(state, bind)));


        /// <summary>Binds a Task-backed failure through a Task-returning continuation that takes caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, FinalError&gt; recovered = await task.BindErrorTaskAsync(retry, static (error, r) =&gt; r.RunTaskAsync(error));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TNextError">Continuation error type.</typeparam>
        /// <param name="state">State passed unchanged to the callback.</param>
        /// <param name="bind">Callback invoked with the value and <paramref name="state"/>.</param>
        /// <returns>A ValueTask-backed pipeline containing the resulting value.</returns>
        public ValueTask<Result<T, TNextError>> BindErrorTaskAsync<TState, TNextError>(
            TState state,
            Func<TError, TState, Task<Result<T, TNextError>>> bind)
            where TNextError : notnull =>
            source.BindErrorTaskAsync(new ValueFunction<TError, Task<Result<T, TNextError>>, StateFunction<TError, TState, Task<Result<T, TNextError>>>>(new StateFunction<TError, TState, Task<Result<T, TNextError>>>(state, bind)));

    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    private static ValueTask<Result<TResult, TError>> MapSource<T, TState, TResult, TError>(
        in ValueTask<Result<T, TError>> source,
        TState state,
        Func<T, TState, TResult> map)
        where TError : notnull => source.IsCompletedSuccessfully
            ? ValueTask.FromResult(source.Result.Map(state, map))
            : AwaitMapSource(source, state, map);

    private static async ValueTask<Result<TResult, TError>> AwaitMapSource<T, TState, TResult, TError>(
        ValueTask<Result<T, TError>> source,
        TState state,
        Func<T, TState, TResult> map)
        where TError : notnull => (await source.ConfigureAwait(false)).Map(state, map);

    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    private static ValueTask<Result<TResult, TError>> BindSource<T, TState, TResult, TError>(
        ValueTask<Result<T, TError>> source,
        TState state,
        Func<T, TState, Result<TResult, TError>> bind)
        where TError : notnull => source.IsCompletedSuccessfully
            ? ValueTask.FromResult(source.Result.Bind(state, bind))
            : AwaitBindSource(source, state, bind);

    private static async ValueTask<Result<TResult, TError>> AwaitBindSource<T, TState, TResult, TError>(
        ValueTask<Result<T, TError>> source,
        TState state,
        Func<T, TState, Result<TResult, TError>> bind)
        where TError : notnull => (await source.ConfigureAwait(false)).Bind(state, bind);

    [SuppressMessage("Design", "MA0042:Do not use blocking calls in an async method", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The synchronous fast path reads the result only after IsCompletedSuccessfully; awaiting a completed task would add a state machine to a path that must not allocate (AGENTS.md, accepted paths allocate 0 B).")]
    private static ValueTask<Result<T, TNextError>> BindErrorSource<T, TState, TError, TNextError>(
        ValueTask<Result<T, TError>> source,
        TState state,
        Func<TError, TState, Result<T, TNextError>> bind)
        where TError : notnull
        where TNextError : notnull => source.IsCompletedSuccessfully
            ? ValueTask.FromResult(source.Result.BindError(state, bind))
            : AwaitBindErrorSource(source, state, bind);

    private static async ValueTask<Result<T, TNextError>> AwaitBindErrorSource<T, TState, TError, TNextError>(
        ValueTask<Result<T, TError>> source,
        TState state,
        Func<TError, TState, Result<T, TNextError>> bind)
        where TError : notnull
        where TNextError : notnull => (await source.ConfigureAwait(false)).BindError(state, bind);
}
