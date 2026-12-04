using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonadicTypes;

/// <summary>Represents either a successful value or a non-null error as a readonly value type.</summary>
/// <example>
/// <code language="csharp">
/// Result&lt;User, LookupError&gt; user = Result&lt;User, LookupError&gt;.Ok(value);
/// </code>
/// </example>
/// <typeparam name="T">Success value type.</typeparam>
/// <typeparam name="E">Error value type.</typeparam>
[SuppressMessage("Style", "MA0204:Remove unnecessary partial modifier", Justification = "The net11.0 build adds the union part (Result.Union.cs); net10.0 compiles this part alone.")]
public readonly partial record struct Result<T, E> where E : notnull
{
    private const int Uninitialized = 0;
    private const int Success = 1;
    private const int Failure = 2;

    private readonly T? _value;
    private readonly E? _error;
    private readonly int _state;

    /// <summary>Gets whether this value was constructed through <see cref="Ok"/> or <see cref="Fail"/>.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (!result.IsInitialized) HandleInvalidState();
    /// </code>
    /// </example>
    public bool IsInitialized => _state != Uninitialized;
    /// <summary>Gets whether this result contains a successful value.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (result.IsSuccess) Consume(result.Value);
    /// </code>
    /// </example>
    public bool IsSuccess => _state == Success;
    /// <summary>Gets whether this result contains an error.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (result.IsFailure) Record(result.Error);
    /// </code>
    /// </example>
    public bool IsFailure => _state == Failure;

    /// <summary>Gets the successful value.</summary>
    /// <example>
    /// <code language="csharp">
    /// User user = result.Value;
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The result is failed or uninitialized.</exception>
    public T Value => _state switch
    {
        Success => _value!,
        Failure => throw new InvalidOperationException("Cannot access Value of a failed Result."),
        _ => throw UninitializedResult(),
    };

    /// <summary>Gets the failure error.</summary>
    /// <example>
    /// <code language="csharp">
    /// LookupError error = result.Error;
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The result is successful or uninitialized.</exception>
    public E Error => _state switch
    {
        Failure => _error!,
        Success => throw new InvalidOperationException("Cannot access Error of a successful Result."),
        _ => throw UninitializedResult(),
    };

    /// <summary>Compares state and only the payload belonging to the active case.</summary>
    /// <example>
    /// <code language="csharp">
    /// bool equal = left.Equals(right);
    /// </code>
    /// </example>
    /// <param name="other">Value to compare with this instance.</param>
    /// <returns>True when both results are in the same case with equal payloads; otherwise false.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Result<T, E> other) => _state == other._state && _state switch
    {
        Success => EqualityComparer<T>.Default.Equals(_value, other._value),
        Failure => EqualityComparer<E>.Default.Equals(_error, other._error),
        _ => true,
    };

    /// <summary>Hashes state and only the payload belonging to the active case.</summary>
    /// <example>
    /// <code language="csharp">
    /// int hash = result.GetHashCode();
    /// </code>
    /// </example>
    /// <returns>A hash code combining the active case and its payload.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode() => _state switch
    {
        Success => unchecked((397 * Success) ^ EqualityComparer<T>.Default.GetHashCode(_value!)),
        Failure => unchecked((397 * Failure) ^ EqualityComparer<E>.Default.GetHashCode(_error!)),
        _ => 0,
    };

    private Result(T? value, E? error, int state) =>
        (_value, _error, _state) = (value, error, state);

    /// <summary>Creates a successful result containing <paramref name="value"/>.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LookupError&gt; result = Result&lt;User, LookupError&gt;.Ok(user);
    /// </code>
    /// </example>
    /// <param name="value">Value to contain.</param>
    /// <returns>A successful result containing <paramref name="value"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, E> Ok(T value) => new(value, default, Success);

    /// <summary>Creates a failed result containing a non-null <paramref name="error"/>.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LookupError&gt; result = Result&lt;User, LookupError&gt;.Fail(error);
    /// </code>
    /// </example>
    /// <param name="error">Error to contain.</param>
    /// <returns>A failed result containing <paramref name="error"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<T, E> Fail(E error) =>
        error is null ? throw new ArgumentNullException(nameof(error)) : new(default, error, Failure);

    /// <summary>Attempts to retrieve the successful value and rejects an uninitialized result.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (result.TryGetValue(out User user)) Consume(user);
    /// </code>
    /// </example>
    /// <param name="value">Receives the successful value when this method returns true; otherwise the default value.</param>
    /// <returns>True when this result is a success; otherwise false.</returns>
    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        ThrowIfUninitialized();
        value = _value;
        return _state == Success;
    }

    /// <summary>Attempts to retrieve the failure error and rejects an uninitialized result.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (result.TryGetError(out LookupError error)) Record(error);
    /// </code>
    /// </example>
    /// <param name="error">Receives the failure error when this method returns true; otherwise the default value.</param>
    /// <returns>True when this result is a failure; otherwise false.</returns>
    public bool TryGetError([MaybeNullWhen(false)] out E error)
    {
        ThrowIfUninitialized();
        error = _error;
        return _state == Failure;
    }

    /// <summary>Folds the active case through exactly one branch function.</summary>
    /// <example>
    /// <code language="csharp">
    /// string text = result.Match(static user =&gt; user.Name, static error =&gt; error.Code);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Folded result type.</typeparam>
    /// <param name="ok">Branch invoked only for success.</param>
    /// <param name="error">Branch invoked only for failure.</param>
    /// <returns>The value returned by the branch for the active case.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    [SuppressMessage("Style", "IDE0046:Convert to conditional expression", Justification = "Folding the success branch in would nest a conditional, which RCS1238 and S3358 refuse; this measured hot path keeps its shape.")]
    public TR Match<TR>(Func<T, TR> ok, Func<E, TR> error)
    {
        if (_state == Success)
        {
            return ok(_value!);
        }

        return _state == Failure
            ? error(_error!)
            : ThrowUninitialized<TR>();
    }

    /// <summary>
    /// Folds the active case while passing caller-owned state to non-capturing
    /// branch functions.
    /// </summary>
    /// <example>
    /// <code language="csharp">
    /// string label = result.Match(prefix, static (user, text) =&gt; text + user.Name, static (error, text) =&gt; text + error.Code);
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TR">Folded result type.</typeparam>
    /// <param name="state">State passed unchanged to the selected branch.</param>
    /// <param name="ok">Success branch.</param>
    /// <param name="error">Failure branch.</param>
    /// <returns>The value returned by the selected branch.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TR Match<TState, TR>(
        TState state,
        Func<T, TState, TR> ok,
        Func<E, TState, TR> error) => _state switch
        {
            Success => ok(_value!, state),
            Failure => error(_error!, state),
            _ => throw UninitializedResult(),
        };

    /// <summary>Folds the active case through allocation-free callable values.</summary>
    /// <example>
    /// <code language="csharp">
    /// string text = result.Match&lt;string, UserName, LookupCode&gt;(default, default);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Folded result type.</typeparam>
    /// <typeparam name="TOk">Success-branch callable type.</typeparam>
    /// <typeparam name="TError">Failure-branch callable type.</typeparam>
    /// <param name="ok">Branch invoked only for success.</param>
    /// <param name="error">Branch invoked only for failure.</param>
    /// <returns>The value returned by the callable for the active case.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TR Match<TR, TOk, TError>(TOk ok, TError error)
        where TOk : struct, IValueFunction<T, TR>
        where TError : struct, IValueFunction<E, TR> => _state switch
        {
            Success => ok.Invoke(_value!),
            Failure => error.Invoke(_error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Executes exactly one action for the active case.</summary>
    /// <example>
    /// <code language="csharp">
    /// result.Switch(RenderUser, RenderLookupError);
    /// </code>
    /// </example>
    /// <param name="ok">Branch invoked only for success.</param>
    /// <param name="error">Branch invoked only for failure.</param>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Switch(Action<T> ok, Action<E> error) =>
        _ = _state switch
        {
            Success => InvokeAction(ok, _value!),
            Failure => InvokeAction(error, _error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Executes exactly one action for the active case, passing caller-owned state.</summary>
    /// <example>
    /// <code language="csharp">
    /// result.Switch(view, static (user, page) =&gt; page.Render(user), static (error, page) =&gt; page.Render(error));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to the active branch.</param>
    /// <param name="ok">Branch invoked only for success.</param>
    /// <param name="error">Branch invoked only for failure.</param>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Switch<TState>(TState state, Action<T, TState> ok, Action<E, TState> error) =>
        _ = _state switch
        {
            Success => InvokeAction(ok, _value!, state),
            Failure => InvokeAction(error, _error!, state),
            _ => throw UninitializedResult(),
        };

    /// <summary>Maps a successful value without changing its type and propagates failures unchanged.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LookupError&gt; normalized = result.Map(static user =&gt; user.Normalize());
    /// </code>
    /// </example>
    /// <param name="map">Function invoked only for success.</param>
    /// <returns>A result containing the mapped value, or this failure unchanged.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, E> Map(Func<T, T> map) => _state switch
    {
        Success => Ok(map(_value!)),
        Failure => this,
        _ => throw UninitializedResult(),
    };

    /// <summary>Maps a successful value through an allocation-free callable and propagates failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LookupError&gt; normalized = result.Map(new NormalizeUser());
    /// </code>
    /// </example>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="map">Allocation-free callable invoked only for success.</param>
    /// <returns>A result containing the mapped value, or this failure unchanged.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, E> Map<TFunction>(TFunction map)
        where TFunction : struct, IValueFunction<T, T> => _state switch
        {
            Success => Ok(map.Invoke(_value!)),
            Failure => this,
            _ => throw UninitializedResult(),
        };

    /// <summary>Maps a successful value through a generated callable wrapper and propagates failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;UserDto, LookupError&gt; dto = result.Map(UserProjections.Functions.ToDto);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Mapped success type.</typeparam>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="map">Allocation-free callable invoked only for success.</param>
    /// <returns>A result containing the mapped value, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Map<TR, TFunction>(ValueFunction<T, TR, TFunction> map)
        where TFunction : struct, IValueFunction<T, TR> => _state switch
        {
            Success => Result<TR, E>.Ok(map.Invoke(_value!)),
            Failure => Result<TR, E>.Fail(_error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Maps a successful value with caller-owned state and propagates failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Invoice, BillingError&gt; invoice = order.Map(taxRate, static (value, rate) =&gt; Invoice.For(value, rate));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TR">Mapped success type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="map"/>.</param>
    /// <param name="map">Function invoked only for success.</param>
    /// <returns>A result containing the mapped value, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Map<TState, TR>(TState state, Func<T, TState, TR> map) => _state switch
    {
        Success => Result<TR, E>.Ok(map(_value!, state)),
        Failure => Result<TR, E>.Fail(_error!),
        _ => throw UninitializedResult(),
    };

    /// <summary>Maps a successful value to another type and propagates failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;string, LookupError&gt; name = result.Map(static user =&gt; user.Name);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Mapped success type.</typeparam>
    /// <param name="map">Function invoked only for success.</param>
    /// <returns>A result containing the mapped value, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Map<TR>(Func<T, TR> map)
    {
        int state = _state;
        if (state == Uninitialized)
        {
            throw UninitializedResult();
        }

        TR? value = state == Success ? map(_value!) : default;
        return new Result<TR, E>(value, _error, state);
    }

    /// <summary>Maps a successful value to another type through an allocation-free callable.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;UserDto, LookupError&gt; dto = result.Map&lt;UserDto, ToUserDto&gt;(default(ToUserDto));
    /// </code>
    /// </example>
    /// <typeparam name="TR">Mapped success type.</typeparam>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="map">Allocation-free callable invoked only for success.</param>
    /// <returns>A result containing the mapped value, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Map<TR, TFunction>(TFunction map)
        where TFunction : struct, IValueFunction<T, TR> => _state switch
        {
            Success => Result<TR, E>.Ok(map.Invoke(_value!)),
            Failure => Result<TR, E>.Fail(_error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Maps the active error to another non-null type and preserves successes.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, ApiError&gt; mapped = result.MapError(ApiError.FromLookup);
    /// </code>
    /// </example>
    /// <typeparam name="TE">Mapped error type.</typeparam>
    /// <param name="map">Function invoked only for failure.</param>
    /// <returns>A result containing the mapped error, or the original success.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, TE> MapError<TE>(Func<E, TE> map) where TE : notnull => _state switch
    {
        Success => Result<T, TE>.Ok(_value!),
        Failure => Result<T, TE>.Fail(map(_error!)),
        _ => throw UninitializedResult(),
    };

    /// <summary>Maps the active error with caller-owned state and preserves successes.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, ApiError&gt; mapped = result.MapError(requestId, static (error, id) =&gt; ApiError.FromLookup(error, id));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TE">Mapped error type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="map"/>.</param>
    /// <param name="map">Function invoked only for failure.</param>
    /// <returns>A result containing the mapped error, or the original success.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, TE> MapError<TState, TE>(TState state, Func<E, TState, TE> map)
        where TE : notnull => _state switch
        {
            Success => Result<T, TE>.Ok(_value!),
            Failure => Result<T, TE>.Fail(map(_error!, state)),
            _ => throw UninitializedResult(),
        };

    /// <summary>Composes a success with another same-shaped result and propagates failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LookupError&gt; active = result.Bind(RequireActiveUser);
    /// </code>
    /// </example>
    /// <param name="next">Continuation invoked only for success.</param>
    /// <returns>The continuation's result, or this failure unchanged.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, E> Bind(Func<T, Result<T, E>> next) => _state switch
    {
        Success => next(_value!),
        Failure => this,
        _ => throw UninitializedResult(),
    };

    /// <summary>Composes a success through an allocation-free same-shaped continuation.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LookupError&gt; active = result.Bind(new RequireActiveUser());
    /// </code>
    /// </example>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="next">Allocation-free callable continuation invoked only for success.</param>
    /// <returns>The continuation's result, or this failure unchanged.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, E> Bind<TFunction>(TFunction next)
        where TFunction : struct, IValueFunction<T, Result<T, E>> => _state switch
        {
            Success => next.Invoke(_value!),
            Failure => this,
            _ => throw UninitializedResult(),
        };

    /// <summary>Composes a success through a generated callable wrapper and propagates failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, LookupError&gt; order = result.Bind(OrderLookups.Functions.FindLatestOrder);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Continuation success type.</typeparam>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="next">Allocation-free callable continuation invoked only for success.</param>
    /// <returns>The continuation's result, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Bind<TR, TFunction>(ValueFunction<T, Result<TR, E>, TFunction> next)
        where TFunction : struct, IValueFunction<T, Result<TR, E>> => _state switch
        {
            Success => next.Invoke(_value!),
            Failure => Result<TR, E>.Fail(_error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Composes a success with caller-owned state and propagates failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, LookupError&gt; order = result.Bind(repository, static (user, orders) =&gt; orders.FindLatest(user.Id));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TR">Continuation success type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="next"/>.</param>
    /// <param name="next">Continuation invoked only for success.</param>
    /// <returns>The continuation's result, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Bind<TState, TR>(TState state, Func<T, TState, Result<TR, E>> next) => _state switch
    {
        Success => next(_value!, state),
        Failure => Result<TR, E>.Fail(_error!),
        _ => throw UninitializedResult(),
    };

    /// <summary>Composes a success with another result and propagates failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, LookupError&gt; order = result.Bind(static user =&gt; FindLatestOrder(user.Id));
    /// </code>
    /// </example>
    /// <typeparam name="TR">Continuation success type.</typeparam>
    /// <param name="next">Continuation invoked only for success.</param>
    /// <returns>The continuation's result, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Bind<TR>(Func<T, Result<TR, E>> next) => _state switch
    {
        Success => next(_value!),
        Failure => Result<TR, E>.Fail(_error!),
        _ => throw UninitializedResult(),
    };

    /// <summary>Composes a success and maps the continuation's error into this result's error type.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Receipt, CheckoutError&gt; receipt = order.Bind(ChargeCard, static error =&gt; CheckoutError.Payment(error));
    /// </code>
    /// </example>
    /// <typeparam name="TR">Continuation success type.</typeparam>
    /// <typeparam name="TNextError">Continuation error type.</typeparam>
    /// <param name="next">Continuation invoked only for success.</param>
    /// <param name="mapNextError">Maps the continuation's error into this result's error type.</param>
    /// <returns>The continuation's result with its error mapped, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Bind<TR, TNextError>(
        Func<T, Result<TR, TNextError>> next,
        Func<TNextError, E> mapNextError)
        where TNextError : notnull => _state switch
        {
            Success => next(_value!).MapError(mapNextError),
            Failure => Result<TR, E>.Fail(_error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Composes with caller-owned state and maps the continuation's error type.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Receipt, CheckoutError&gt; receipt = order.Bind(gateway, static (value, payments) =&gt; payments.Charge(value), static error =&gt; CheckoutError.Payment(error));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TR">Continuation success type.</typeparam>
    /// <typeparam name="TNextError">Continuation error type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="next"/>.</param>
    /// <param name="next">Continuation invoked only for success.</param>
    /// <param name="mapNextError">Maps the continuation's error into this result's error type.</param>
    /// <returns>The continuation's result with its error mapped, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Bind<TState, TR, TNextError>(
        TState state,
        Func<T, TState, Result<TR, TNextError>> next,
        Func<TNextError, E> mapNextError)
        where TNextError : notnull => _state switch
        {
            Success => next(_value!, state).MapError(mapNextError),
            Failure => Result<TR, E>.Fail(_error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Composes a success through an allocation-free callable and propagates failures.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, LookupError&gt; order = result.Bind&lt;Order, LoadLatestOrder&gt;(default(LoadLatestOrder));
    /// </code>
    /// </example>
    /// <typeparam name="TR">Continuation success type.</typeparam>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="next">Allocation-free callable continuation invoked only for success.</param>
    /// <returns>The continuation's result, or the original failure.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TR, E> Bind<TR, TFunction>(TFunction next)
        where TFunction : struct, IValueFunction<T, Result<TR, E>> => _state switch
        {
            Success => next.Invoke(_value!),
            Failure => Result<TR, E>.Fail(_error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Composes the failure case while preserving a successful value.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, FinalError&gt; recovered = result.BindError(RetryLookup);
    /// </code>
    /// </example>
    /// <typeparam name="TNextError">Error type returned by the failure continuation.</typeparam>
    /// <param name="next">Continuation invoked only when this result is a failure.</param>
    /// <returns>The unchanged success or the result returned by <paramref name="next"/>.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, TNextError> BindError<TNextError>(Func<E, Result<T, TNextError>> next)
        where TNextError : notnull => _state switch
        {
            Success => Result<T, TNextError>.Ok(_value!),
            Failure => next(_error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Composes the failure case with caller-owned state.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, FinalError&gt; recovered = result.BindError(cache, static (error, users) =&gt; users.Lookup(error.Key));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state passed to the continuation.</typeparam>
    /// <typeparam name="TNextError">Error type returned by the failure continuation.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="next"/>.</param>
    /// <param name="next">Continuation invoked only when this result is a failure.</param>
    /// <returns>The unchanged success or the result returned by <paramref name="next"/>.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, TNextError> BindError<TState, TNextError>(
        TState state,
        Func<E, TState, Result<T, TNextError>> next)
        where TNextError : notnull => _state switch
        {
            Success => Result<T, TNextError>.Ok(_value!),
            Failure => next(_error!, state),
            _ => throw UninitializedResult(),
        };

    /// <summary>Composes the failure case through an allocation-free callable value.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, FinalError&gt; recovered = result.BindError&lt;FinalError, RetryLookup&gt;(default(RetryLookup));
    /// </code>
    /// </example>
    /// <typeparam name="TNextError">Error type returned by the failure continuation.</typeparam>
    /// <typeparam name="TFunction">Callable value type.</typeparam>
    /// <param name="next">Continuation invoked only when this result is a failure.</param>
    /// <returns>The unchanged success or the result returned by <paramref name="next"/>.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, TNextError> BindError<TNextError, TFunction>(TFunction next)
        where TNextError : notnull
        where TFunction : struct, IValueFunction<E, Result<T, TNextError>> => _state switch
        {
            Success => Result<T, TNextError>.Ok(_value!),
            Failure => next.Invoke(_error!),
            _ => throw UninitializedResult(),
        };

    /// <summary>Transforms both cases without invoking the inactive branch.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;UserDto, ProblemCode&gt; mapped = result.BiMap(UserDto.From, ProblemCode.From);
    /// </code>
    /// </example>
    /// <typeparam name="TResult">Mapped success type.</typeparam>
    /// <typeparam name="TNextError">Mapped error type.</typeparam>
    /// <param name="mapValue">Success mapping function.</param>
    /// <param name="mapError">Failure mapping function.</param>
    /// <returns>A result containing the mapped active case.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TResult, TNextError> BiMap<TResult, TNextError>(
        Func<T, TResult> mapValue,
        Func<E, TNextError> mapError)
        where TNextError : notnull => _state switch
        {
            Success => Result<TResult, TNextError>.Ok(mapValue(_value!)),
            Failure => Result<TResult, TNextError>.Fail(mapError(_error!)),
            _ => throw UninitializedResult(),
        };

    /// <summary>Transforms both cases with caller-owned state, without invoking the inactive branch.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;UserDto, ProblemCode&gt; mapped = result.BiMap(culture, static (user, c) =&gt; UserDto.From(user, c), static (error, c) =&gt; ProblemCode.From(error, c));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TResult">Mapped success type.</typeparam>
    /// <typeparam name="TNextError">Mapped error type.</typeparam>
    /// <param name="state">State passed unchanged to the active mapping.</param>
    /// <param name="mapValue">Success mapping function.</param>
    /// <param name="mapError">Failure mapping function.</param>
    /// <returns>A result containing the mapped active case.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<TResult, TNextError> BiMap<TState, TResult, TNextError>(
        TState state,
        Func<T, TState, TResult> mapValue,
        Func<E, TState, TNextError> mapError)
        where TNextError : notnull => _state switch
        {
            Success => Result<TResult, TNextError>.Ok(mapValue(_value!, state)),
            Failure => Result<TResult, TNextError>.Fail(mapError(_error!, state)),
            _ => throw UninitializedResult(),
        };

    /// <summary>Recovers a failure through <paramref name="recover"/> and preserves successes.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Settings, ReadError&gt; settings = primary.Recover(ReadFallback);
    /// </code>
    /// </example>
    /// <param name="recover">Recovery invoked only for failure.</param>
    /// <returns>This success, or the result returned by <paramref name="recover"/>.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, E> Recover(Func<E, Result<T, E>> recover) => _state switch
    {
        Success => this,
        Failure => recover(_error!),
        _ => throw UninitializedResult(),
    };

    /// <summary>Recovers a failure while passing caller-owned state to a non-capturing function.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Settings, ReadError&gt; settings = primary.Recover(path, static (error, value) =&gt; ReadFallback(error, value));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to the recovery function.</param>
    /// <param name="recover">Function invoked only for a failure.</param>
    /// <returns>This success or the recovery result.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, E> Recover<TState>(TState state, Func<E, TState, Result<T, E>> recover) => _state switch
    {
        Success => this,
        Failure => recover(_error!, state),
        _ => throw UninitializedResult(),
    };

    /// <summary>Returns the success value or an eagerly supplied fallback.</summary>
    /// <example>
    /// <code language="csharp">
    /// User user = result.ValueOr(User.Anonymous);
    /// </code>
    /// </example>
    /// <param name="fallback">Value returned for a failure.</param>
    /// <returns>The success value or <paramref name="fallback"/>.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T ValueOr(T fallback) => _state switch
    {
        Success => _value!,
        Failure => fallback,
        _ => throw UninitializedResult(),
    };

    /// <summary>Returns the success value or lazily maps the active error to a fallback.</summary>
    /// <example>
    /// <code language="csharp">
    /// User user = result.ValueOrElse(static error =&gt; User.Missing(error.Code));
    /// </code>
    /// </example>
    /// <param name="fallback">Function invoked only for a failure.</param>
    /// <returns>The success value or the fallback value.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T ValueOrElse(Func<E, T> fallback) => _state switch
    {
        Success => _value!,
        Failure => fallback(_error!),
        _ => throw UninitializedResult(),
    };

    /// <summary>Returns the success value or maps the active error with caller-owned state.</summary>
    /// <example>
    /// <code language="csharp">
    /// User user = result.ValueOrElse(id, static (error, key) =&gt; User.Missing(key, error.Code));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to the fallback function.</param>
    /// <param name="fallback">Function invoked only for a failure.</param>
    /// <returns>The success value or the fallback value.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public T ValueOrElse<TState>(TState state, Func<E, TState, T> fallback) => _state switch
    {
        Success => _value!,
        Failure => fallback(_error!, state),
        _ => throw UninitializedResult(),
    };

    /// <summary>Converts a success to failure when <paramref name="predicate"/> is false.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; valid = order.Ensure(static value =&gt; value.Lines.Count &gt; 0, static _ =&gt; CheckoutError.EmptyOrder);
    /// </code>
    /// </example>
    /// <param name="predicate">Predicate invoked only for success.</param>
    /// <param name="onFailure">Factory for the error used when the predicate rejects the value.</param>
    /// <returns>This result, or a failure from <paramref name="onFailure"/> when the predicate rejects the value.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, E> Ensure(Func<T, bool> predicate, Func<T, E> onFailure) => _state switch
    {
        Success when predicate(_value!) => this,
        Success => Fail(onFailure(_value!)),
        Failure => this,
        _ => throw UninitializedResult(),
    };

    /// <summary>Validates a success while passing caller-owned state to both callbacks.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; valid = order.Ensure(limit, static (value, max) =&gt; value.Total &lt;= max, static (_, max) =&gt; CheckoutError.OverLimit(max));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="predicate"/>.</param>
    /// <param name="predicate">Predicate invoked only for success.</param>
    /// <param name="onFailure">Factory for the error used when the predicate rejects the value.</param>
    /// <returns>This result, or a failure from <paramref name="onFailure"/> when the predicate rejects the value.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Result<T, E> Ensure<TState>(
        TState state,
        Func<T, TState, bool> predicate,
        Func<T, TState, E> onFailure) => _state switch
        {
            Success when predicate(_value!, state) => this,
            Success => Fail(onFailure(_value!, state)),
            Failure => this,
            _ => throw UninitializedResult(),
        };

    /// <summary>Invokes <paramref name="action"/> only for success and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = order.Tap(AuditOrder);
    /// </code>
    /// </example>
    /// <param name="action">Action invoked only for success.</param>
    /// <returns>This result, unchanged.</returns>
    public Result<T, E> Tap(Action<T> action)
    {
        ThrowIfUninitialized();
        if (_state == Success)
        {
            action(_value!);
        }

        return this;
    }

    /// <summary>Invokes an allocation-free action only for success and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = order.Tap(new AuditOrder());
    /// </code>
    /// </example>
    /// <typeparam name="TAction">Callable action type.</typeparam>
    /// <param name="action">Action invoked only for success.</param>
    /// <returns>This result, unchanged.</returns>
    public Result<T, E> Tap<TAction>(TAction action)
        where TAction : struct, IValueAction<T>
    {
        ThrowIfUninitialized();
        if (_state == Success)
        {
            action.Invoke(_value!);
        }

        return this;
    }

    /// <summary>Invokes a generated callable action only for success and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = order.Tap(OrderAudit.Functions.Record);
    /// </code>
    /// </example>
    /// <typeparam name="TAction">Callable action type.</typeparam>
    /// <param name="action">Action invoked only for success.</param>
    /// <returns>This result, unchanged.</returns>
    public Result<T, E> Tap<TAction>(ValueAction<T, TAction> action)
        where TAction : struct, IValueAction<T>
    {
        ThrowIfUninitialized();
        if (_state == Success)
        {
            action.Invoke(_value!);
        }

        return this;
    }

    /// <summary>Invokes a success action with caller-owned state and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = order.Tap(log, static (value, audit) =&gt; audit.Record(value.Id));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="action"/>.</param>
    /// <param name="action">Action invoked only for success.</param>
    /// <returns>This result, unchanged.</returns>
    public Result<T, E> Tap<TState>(TState state, Action<T, TState> action)
    {
        ThrowIfUninitialized();
        if (_state == Success)
        {
            action(_value!, state);
        }

        return this;
    }

    /// <summary>Asynchronously invokes <paramref name="action"/> only for success.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = await order.TapAsync(AuditOrderAsync);
    /// </code>
    /// </example>
    /// <param name="action">Action invoked only for success.</param>
    /// <returns>An awaitable that completes with this result, unchanged.</returns>
    public async ValueTask<Result<T, E>> TapAsync(Func<T, ValueTask> action)
    {
        ThrowIfUninitialized();
        if (_state == Success)
        {
            await action(_value!).ConfigureAwait(false);
        }

        return this;
    }

    /// <summary>Asynchronously invokes <paramref name="action"/> only for success, passing caller-owned state.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = await order.TapAsync(audit, static (value, log) =&gt; log.RecordAsync(value));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to the action.</param>
    /// <param name="action">Action invoked only for success.</param>
    /// <returns>This result, once the action has completed.</returns>
    /// <exception cref="InvalidOperationException">The result is uninitialized.</exception>
    public async ValueTask<Result<T, E>> TapAsync<TState>(TState state, Func<T, TState, ValueTask> action)
    {
        ThrowIfUninitialized();
        if (_state == Success)
        {
            await action(_value!, state).ConfigureAwait(false);
        }

        return this;
    }

    /// <summary>Invokes <paramref name="action"/> only for failure and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = order.TapError(RecordFailure);
    /// </code>
    /// </example>
    /// <param name="action">Action invoked only for failure.</param>
    /// <returns>This result, unchanged.</returns>
    public Result<T, E> TapError(Action<E> action)
    {
        ThrowIfUninitialized();
        if (_state == Failure)
        {
            action(_error!);
        }

        return this;
    }

    /// <summary>Invokes an allocation-free action only for failure and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = order.TapError(new RecordCheckoutFailure());
    /// </code>
    /// </example>
    /// <typeparam name="TAction">Callable action type.</typeparam>
    /// <param name="action">Action invoked only for failure.</param>
    /// <returns>This result, unchanged.</returns>
    public Result<T, E> TapError<TAction>(TAction action)
        where TAction : struct, IValueAction<E>
    {
        ThrowIfUninitialized();
        if (_state == Failure)
        {
            action.Invoke(_error!);
        }

        return this;
    }

    /// <summary>Invokes a generated callable action only for failure and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = order.TapError(CheckoutAudit.Functions.RecordFailure);
    /// </code>
    /// </example>
    /// <typeparam name="TAction">Callable action type.</typeparam>
    /// <param name="action">Action invoked only for failure.</param>
    /// <returns>This result, unchanged.</returns>
    public Result<T, E> TapError<TAction>(ValueAction<E, TAction> action)
        where TAction : struct, IValueAction<E>
    {
        ThrowIfUninitialized();
        if (_state == Failure)
        {
            action.Invoke(_error!);
        }

        return this;
    }

    /// <summary>Invokes a failure action with caller-owned state and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; observed = order.TapError(log, static (error, audit) =&gt; audit.Record(error.Code));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="action"/>.</param>
    /// <param name="action">Action invoked only for failure.</param>
    /// <returns>This result, unchanged.</returns>
    public Result<T, E> TapError<TState>(TState state, Action<E, TState> action)
    {
        ThrowIfUninitialized();
        if (_state == Failure)
        {
            action(_error!, state);
        }

        return this;
    }

    /// <summary>Invokes a synchronous finalizer for either initialized case and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; completed = order.Finally(timer, static value =&gt; value.Stop());
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="action"/>.</param>
    /// <param name="action">Action invoked once for either case.</param>
    /// <returns>This result, unchanged.</returns>
    public Result<T, E> Finally<TState>(TState state, Action<TState> action)
    {
        ThrowIfUninitialized();
        action(state);
        return this;
    }

    /// <summary>Invokes an asynchronous finalizer for either initialized case and returns this result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Order, CheckoutError&gt; completed = await order.FinallyAsync(scope, static value =&gt; value.DisposeAsync());
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="action"/>.</param>
    /// <param name="action">Action invoked once for either case.</param>
    /// <returns>An awaitable that completes with this result, unchanged.</returns>
    public async ValueTask<Result<T, E>> FinallyAsync<TState>(TState state, Func<TState, ValueTask> action)
    {
        ThrowIfUninitialized();
        await action(state).ConfigureAwait(false);
        return this;
    }

    /// <summary>Returns <c language="csharp">Ok(value)</c>, <c language="csharp">Fail(error)</c>, or <c language="csharp">Uninitialized</c>.</summary>
    /// <example>
    /// <code language="csharp">
    /// logger.LogDebug("Lookup result: {Result}", result.ToString());
    /// </code>
    /// </example>
    /// <returns>A diagnostic description of the active case.</returns>
    public override string ToString() => _state switch
    {
        Success => $"Ok({_value})",
        Failure => $"Fail({_error})",
        _ => "Uninitialized",
    };

    /// <summary>Converts a success value into a successful result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LookupError&gt; result = user;
    /// </code>
    /// </example>
    /// <param name="value">Value to contain.</param>
    /// <returns>A successful result containing <paramref name="value"/>.</returns>
    public static implicit operator Result<T, E>(T value) => Ok(value);
    /// <summary>Converts an error into a failed result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;User, LookupError&gt; result = LookupError.NotFound;
    /// </code>
    /// </example>
    /// <param name="error">Error to contain.</param>
    /// <returns>A failed result containing <paramref name="error"/>.</returns>
    public static implicit operator Result<T, E>(E error) => Fail(error);

    /// <summary>Deconstructs the active case for positional pattern matching.</summary>
    /// <example>
    /// <code language="csharp">
    /// string text = result switch { (true, User user, _) =&gt; user.Name, (false, _, LookupError error) =&gt; error.Code };
    /// </code>
    /// </example>
    /// <param name="isSuccess">Receives true for success and false for failure.</param>
    /// <param name="value">Receives the success value, or default for failure.</param>
    /// <param name="error">Receives the failure value, or default for success.</param>
    public void Deconstruct(
        out bool isSuccess,
        [MaybeNull] out T value,
        [MaybeNull] out E error)
    {
        ThrowIfUninitialized();
        isSuccess = _state == Success;
        value = _value;
        error = _error;
    }

    private void ThrowIfUninitialized()
    {
        if (_state == Uninitialized)
        {
            throw UninitializedResult();
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static InvalidOperationException UninitializedResult() =>
        new("A default Result is uninitialized. Construct it with Ok or Fail before use.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte InvokeAction<TValue>(Action<TValue> action, TValue value)
    {
        action(value);
        return 0;
    }

    private static byte InvokeAction<TValue, TState>(Action<TValue, TState> action, TValue value, TState state)
    {
        action(value, state);
        return 0;
    }

    [DoesNotReturn]
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static TR ThrowUninitialized<TR>() => throw UninitializedResult();

}
