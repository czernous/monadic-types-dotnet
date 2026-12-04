using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace MonadicTypes;

/// <summary>Represents either one non-null value or no value without heap allocation.</summary>
/// <example>
/// <code language="csharp">
/// Option&lt;User&gt; user = Option&lt;User&gt;.Some(value);
/// </code>
/// </example>
/// <typeparam name="T">Contained value type.</typeparam>
[SuppressMessage("Style", "MA0204:Remove unnecessary partial modifier", Justification = "The net11.0 build adds the union part (Option.Union.cs); net10.0 compiles this part alone.")]
public readonly partial record struct Option<T>
{
    private readonly T? _value;

    /// <summary>Gets whether this option contains a value.</summary>
    /// <example>
    /// <code language="csharp">
    /// bool present = option.HasValue;
    /// </code>
    /// </example>
    public bool HasValue { get; }
    /// <summary>Gets whether this option is the <c language="csharp">Some</c> case.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (option.IsSome) Consume(option.Value);
    /// </code>
    /// </example>
    public bool IsSome => HasValue;
    /// <summary>Gets whether this option is the <c language="csharp">None</c> case.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (option.IsNone) HandleAbsence();
    /// </code>
    /// </example>
    public bool IsNone => !HasValue;

    /// <summary>Gets the contained value.</summary>
    /// <example>
    /// <code language="csharp">
    /// User user = option.Value;
    /// </code>
    /// </example>
    /// <exception cref="InvalidOperationException">The option is <c language="csharp">None</c>.</exception>
    public T Value => HasValue
        ? _value!
        : throw new InvalidOperationException("Cannot access Value of a None Option.");

    /// <summary>Compares presence and, only when present, the contained value.</summary>
    /// <example>
    /// <code language="csharp">
    /// bool equal = left.Equals(right);
    /// </code>
    /// </example>
    /// <param name="other">Value to compare with this instance.</param>
    /// <returns><see langword="true"/> when both are None, or both are Some with equal values.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Equals(Option<T> other) =>
        HasValue == other.HasValue
        && (!HasValue || EqualityComparer<T>.Default.Equals(_value, other._value));

    /// <summary>Hashes presence and, only when present, the contained value.</summary>
    /// <returns>Zero for None; otherwise a hash of the contained value.</returns>
    /// <example>
    /// <code language="csharp">
    /// int hash = option.GetHashCode();
    /// </code>
    /// </example>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public override int GetHashCode() => HasValue
        ? unchecked((397 * 1) ^ EqualityComparer<T>.Default.GetHashCode(_value!))
        : 0;

    private Option(T value)
    {
        _value = value;
        HasValue = true;
    }

    /// <summary>Creates an option containing a non-null value.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;User&gt; option = Option&lt;User&gt;.Some(user);
    /// </code>
    /// </example>
    /// <param name="value">Value to contain.</param>
    /// <returns>A populated option.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Option<T> Some(T value) =>
        value is null ? throw new ArgumentNullException(nameof(value)) : new(value);

    /// <summary>Gets the empty option.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;User&gt; option = Option&lt;User&gt;.None;
    /// </code>
    /// </example>
    public static Option<T> None => default;

    /// <summary>Attempts to retrieve the contained value.</summary>
    /// <example>
    /// <code language="csharp">
    /// if (option.TryGetValue(out User user)) Consume(user);
    /// </code>
    /// </example>
    /// <param name="value">Receives the value when present.</param>
    /// <returns><see langword="true"/> when populated; otherwise <see langword="false"/>.</returns>
    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        value = _value;
        return HasValue;
    }

    /// <summary>Folds the active case into one output value.</summary>
    /// <example>
    /// <code language="csharp">
    /// string name = option.Match(static user =&gt; user.Name, static () =&gt; "Unknown");
    /// </code>
    /// </example>
    /// <typeparam name="TR">Output type.</typeparam>
    /// <param name="some">Function invoked for a populated option.</param>
    /// <param name="none">Function invoked for an empty option.</param>
    /// <returns>The selected function's output.</returns>
    public TR Match<TR>(Func<T, TR> some, Func<TR> none) =>
        HasValue ? some(_value!) : none();

    /// <summary>Folds the active case while passing caller-owned state to non-capturing functions.</summary>
    /// <example>
    /// <code language="csharp">
    /// string greeting = option.Match(locale, static (user, culture) =&gt; user.GreetingFor(culture), static culture =&gt; culture.Anonymous);
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TR">Output type.</typeparam>
    /// <param name="state">State passed unchanged to the selected branch.</param>
    /// <param name="some">Function invoked for a populated option.</param>
    /// <param name="none">Function invoked for an empty option.</param>
    /// <returns>The selected function's output.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TR Match<TState, TR>(
        TState state,
        Func<T, TState, TR> some,
        Func<TState, TR> none) => HasValue ? some(_value!, state) : none(state);

    /// <summary>Folds the active case through allocation-free callable values.</summary>
    /// <example>
    /// <code language="csharp">
    /// string label = option.Match&lt;string, DescribeUser, DescribeMissing&gt;(default, default);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Output type.</typeparam>
    /// <typeparam name="TSome">Populated-case callable type.</typeparam>
    /// <typeparam name="TNone">Empty-case callable type accepting <see cref="Unit"/>.</typeparam>
    /// <param name="some">Callable invoked for a populated option.</param>
    /// <param name="none">Callable invoked for an empty option.</param>
    /// <returns>The selected callable's output.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public TR Match<TR, TSome, TNone>(TSome some, TNone none)
        where TSome : struct, IValueFunction<T, TR>
        where TNone : struct, IValueFunction<Unit, TR> =>
        HasValue ? some.Invoke(_value!) : none.Invoke(Unit.Value);

    /// <summary>Executes exactly one action for the active case.</summary>
    /// <example>
    /// <code language="csharp">
    /// option.Switch(RenderUser, RenderMissingUser);
    /// </code>
    /// </example>
    /// <param name="some">Action invoked for a populated option.</param>
    /// <param name="none">Action invoked for an empty option.</param>
    public void Switch(Action<T> some, Action none)
    {
        if (HasValue)
        {
            some(_value!);
        }
        else
        {
            none();
        }
    }

    /// <summary>Executes exactly one action for the active case, passing caller-owned state.</summary>
    /// <example>
    /// <code language="csharp">
    /// option.Switch(page, static (user, view) =&gt; view.Render(user), static view =&gt; view.RenderMissingUser());
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to the active action.</param>
    /// <param name="some">Action invoked for a populated option.</param>
    /// <param name="none">Action invoked for an empty option.</param>
    public void Switch<TState>(TState state, Action<T, TState> some, Action<TState> none)
    {
        if (HasValue)
        {
            some(_value!, state);
        }
        else
        {
            none(state);
        }
    }

    /// <summary>Maps a present value and propagates <c language="csharp">None</c>.</summary>
    /// <typeparam name="TR">Mapped value type.</typeparam>
    /// <param name="map">Function invoked only for <c language="csharp">Some</c>.</param>
    /// <returns>Some containing the projection for a present value; otherwise None.</returns>
    /// <remarks>The projection must return a non-null value. For nullable members, use Bind with Option.FromNullable to turn null into None.</remarks>
    /// <exception cref="ArgumentNullException">A present value's projection returns null, including an empty nullable value type.</exception>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;int&gt; id = option.Map(static user =&gt; user.Id);
    /// </code>
    /// </example>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> Map<TR>(Func<T, TR> map) =>
        HasValue ? Option<TR>.Some(map(_value!)) : Option<TR>.None;

    /// <summary>Maps a present value through an allocation-free callable and propagates <c language="csharp">None</c>.</summary>
    /// <returns>Some containing the callable's output for a present value; otherwise None.</returns>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;int&gt; id = option.Map&lt;int, GetId&gt;(new GetId());
    /// </code>
    /// </example>
    /// <typeparam name="TR">Mapped value type.</typeparam>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="map">Allocation-free callable invoked only for <c language="csharp">Some</c>.</param>
    /// <exception cref="ArgumentNullException">A present value's projection returns null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> Map<TR, TFunction>(TFunction map)
        where TFunction : struct, IValueFunction<T, TR> =>
        HasValue ? Option<TR>.Some(map.Invoke(_value!)) : Option<TR>.None;

    /// <summary>Maps a present value through a generated callable wrapper and propagates <c language="csharp">None</c>.</summary>
    /// <returns>Some containing the callable's output for a present value; otherwise None.</returns>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;int&gt; id = option.Map(Users.Functions.GetId);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Mapped value type.</typeparam>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="map">Allocation-free callable invoked only for <c language="csharp">Some</c>.</param>
    /// <exception cref="ArgumentNullException">A present value's projection returns null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> Map<TR, TFunction>(ValueFunction<T, TR, TFunction> map)
        where TFunction : struct, IValueFunction<T, TR> =>
        HasValue ? Option<TR>.Some(map.Invoke(_value!)) : Option<TR>.None;

    /// <summary>Maps a present value while passing caller-owned state to a non-capturing function.</summary>
    /// <returns>Some containing the projection for a present value; otherwise None.</returns>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;decimal&gt; total = order.Map(taxRate, static (value, rate) =&gt; value.Subtotal * (1 + rate));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TR">Mapped value type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="map"/>.</param>
    /// <param name="map">Function invoked only for <c language="csharp">Some</c>.</param>
    /// <exception cref="ArgumentNullException">A present value's projection returns null.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> Map<TState, TR>(TState state, Func<T, TState, TR> map) =>
        HasValue ? Option<TR>.Some(map(_value!, state)) : Option<TR>.None;

    /// <summary>Maps a present value through a nullable reference projection, treating null as <c language="csharp">None</c>.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;string&gt; nickname = person.MapNullable(static value =&gt; value.Nickname);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Projected reference type.</typeparam>
    /// <param name="map">Projection invoked only for <c language="csharp">Some</c>.</param>
    /// <returns><c language="csharp">Some</c> for a non-null projection, otherwise <c language="csharp">None</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> MapNullable<TR>(Func<T, TR?> map)
        where TR : class
    {
        if (!HasValue)
        {
            return Option<TR>.None;
        }

        TR? value = map(_value!);
        return value is null ? Option<TR>.None : Option<TR>.Some(value);
    }

    /// <summary>
    /// Maps a present value through a nullable reference projection with caller-owned state, treating null as
    /// <c language="csharp">None</c>.
    /// </summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;string&gt; label = person.MapNullable(culture, static (value, c) =&gt; value.LabelFor(c));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TR">Projected reference type.</typeparam>
    /// <param name="state">State passed unchanged to the projection.</param>
    /// <param name="map">Projection invoked only for <c language="csharp">Some</c>.</param>
    /// <returns><c language="csharp">Some</c> for a non-null projection, otherwise <c language="csharp">None</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> MapNullable<TState, TR>(TState state, Func<T, TState, TR?> map)
        where TR : class
    {
        if (!HasValue)
        {
            return Option<TR>.None;
        }

        TR? value = map(_value!, state);
        return value is null ? Option<TR>.None : Option<TR>.Some(value);
    }

    /// <summary>Maps a present value through a nullable value projection, treating no value as <c language="csharp">None</c>.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;Guid&gt; id = person.MapNullableValue(static value =&gt; value.UserId);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Projected value type.</typeparam>
    /// <param name="map">Projection invoked only for <c language="csharp">Some</c>.</param>
    /// <returns><c language="csharp">Some</c> for a present projection, otherwise <c language="csharp">None</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> MapNullableValue<TR>(Func<T, TR?> map)
        where TR : struct
    {
        if (!HasValue)
        {
            return Option<TR>.None;
        }

        TR? value = map(_value!);
        return value.HasValue ? Option<TR>.Some(value.Value) : Option<TR>.None;
    }

    /// <summary>
    /// Maps a present value through a nullable value projection with caller-owned state, treating no value as
    /// <c language="csharp">None</c>.
    /// </summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;Guid&gt; id = person.MapNullableValue(directory, static (value, d) =&gt; d.FindId(value));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TR">Projected value type.</typeparam>
    /// <param name="state">State passed unchanged to the projection.</param>
    /// <param name="map">Projection invoked only for <c language="csharp">Some</c>.</param>
    /// <returns><c language="csharp">Some</c> for a present projection, otherwise <c language="csharp">None</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> MapNullableValue<TState, TR>(TState state, Func<T, TState, TR?> map)
        where TR : struct
    {
        if (!HasValue)
        {
            return Option<TR>.None;
        }

        TR? value = map(_value!, state);
        return value.HasValue ? Option<TR>.Some(value.Value) : Option<TR>.None;
    }

    /// <summary>Composes a present value with another optional operation and propagates <c language="csharp">None</c>.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;Address&gt; address = option.Bind(static user =&gt; user.PrimaryAddress);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Continuation value type.</typeparam>
    /// <param name="bind">Continuation invoked only for <c language="csharp">Some</c>.</param>
    /// <returns>The continuation's option for a present value; otherwise None.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> Bind<TR>(Func<T, Option<TR>> bind) =>
        HasValue ? bind(_value!) : Option<TR>.None;

    /// <summary>Composes through an allocation-free callable and propagates <c language="csharp">None</c>.</summary>
    /// <returns>The callable's option for a present value; otherwise None.</returns>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;Address&gt; address = option.Bind&lt;Address, FindPrimaryAddress&gt;(new FindPrimaryAddress());
    /// </code>
    /// </example>
    /// <typeparam name="TR">Continuation value type.</typeparam>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="bind">Allocation-free callable continuation invoked only for <c language="csharp">Some</c>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> Bind<TR, TFunction>(TFunction bind)
        where TFunction : struct, IValueFunction<T, Option<TR>> =>
        HasValue ? bind.Invoke(_value!) : Option<TR>.None;

    /// <summary>Composes through a generated callable wrapper and propagates <c language="csharp">None</c>.</summary>
    /// <returns>The callable's option for a present value; otherwise None.</returns>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;Address&gt; address = option.Bind(Users.Functions.FindPrimaryAddress);
    /// </code>
    /// </example>
    /// <typeparam name="TR">Continuation value type.</typeparam>
    /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
    /// <param name="bind">Allocation-free callable continuation invoked only for <c language="csharp">Some</c>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> Bind<TR, TFunction>(ValueFunction<T, Option<TR>, TFunction> bind)
        where TFunction : struct, IValueFunction<T, Option<TR>> =>
        HasValue ? bind.Invoke(_value!) : Option<TR>.None;

    /// <summary>Composes while passing caller-owned state to a non-capturing continuation.</summary>
    /// <returns>The continuation's option for a present value; otherwise None.</returns>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;Invoice&gt; invoice = order.Bind(invoices, static (value, store) =&gt; store.Find(value.InvoiceId));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <typeparam name="TR">Continuation value type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="bind"/>.</param>
    /// <param name="bind">Continuation invoked only for <c language="csharp">Some</c>.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<TR> Bind<TState, TR>(TState state, Func<T, TState, Option<TR>> bind) =>
        HasValue ? bind(_value!, state) : Option<TR>.None;

    /// <summary>Observes a present value and returns this option unchanged.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;User&gt; observed = option.Tap(static user =&gt; audit.Record(user));
    /// </code>
    /// </example>
    /// <param name="action">Action invoked only for <c language="csharp">Some</c>.</param>
    /// <returns>This option unchanged.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<T> Tap(Action<T> action)
    {
        if (HasValue)
        {
            action(_value!);
        }

        return this;
    }

    /// <summary>Observes a present value through an allocation-free callable and returns this option unchanged.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;User&gt; observed = option.Tap(new AuditUser());
    /// </code>
    /// </example>
    /// <typeparam name="TAction">Callable action type.</typeparam>
    /// <param name="action">Action invoked only for <c language="csharp">Some</c>.</param>
    /// <returns>This option unchanged.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<T> Tap<TAction>(TAction action)
        where TAction : struct, IValueAction<T>
    {
        if (HasValue)
        {
            action.Invoke(_value!);
        }

        return this;
    }

    /// <summary>Observes a present value through a generated callable wrapper.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;User&gt; observed = option.Tap(Users.Functions.AuditUser);
    /// </code>
    /// </example>
    /// <typeparam name="TAction">Callable action type.</typeparam>
    /// <param name="action">Action invoked only for <c language="csharp">Some</c>.</param>
    /// <returns>This option unchanged.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<T> Tap<TAction>(ValueAction<T, TAction> action)
        where TAction : struct, IValueAction<T>
    {
        if (HasValue)
        {
            action.Invoke(_value!);
        }

        return this;
    }

    /// <summary>Observes a present value while passing caller-owned state.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;User&gt; observed = option.Tap(audit, static (user, log) =&gt; log.Record(user));
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to the action.</param>
    /// <param name="action">Action invoked only for <c language="csharp">Some</c>.</param>
    /// <returns>This option unchanged.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<T> Tap<TState>(TState state, Action<T, TState> action)
    {
        if (HasValue)
        {
            action(_value!, state);
        }

        return this;
    }

    /// <summary>Combines two options in argument order.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;(User First, Account Second)&gt; loaded = user.Zip(account);
    /// </code>
    /// </example>
    /// <typeparam name="TOther">Second option value type.</typeparam>
    /// <param name="other">Second option.</param>
    /// <returns><c language="csharp">Some</c> containing both values when both options are present; otherwise <c language="csharp">None</c>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Option<(T First, TOther Second)> Zip<TOther>(Option<TOther> other) =>
        HasValue && other.HasValue
            ? Option<(T First, TOther Second)>.Some((_value!, other.Value))
            : Option<(T First, TOther Second)>.None;

    /// <summary>Retains a present value only when <paramref name="predicate"/> returns true.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;User&gt; active = option.Filter(static user =&gt; user.IsActive);
    /// </code>
    /// </example>
    /// <param name="predicate">Predicate invoked only for a present value.</param>
    /// <returns>This option when present and accepted; otherwise None.</returns>
    public Option<T> Filter(Func<T, bool> predicate) =>
        HasValue && predicate(_value!) ? this : None;

    /// <summary>Filters a present value while passing caller-owned state to the predicate.</summary>
    /// <returns>This option when present and accepted; otherwise None.</returns>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;Order&gt; large = order.Filter(threshold, static (value, minimum) =&gt; value.Total &gt;= minimum);
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="predicate"/>.</param>
    /// <param name="predicate">Predicate invoked only for a present value.</param>
    public Option<T> Filter<TState>(TState state, Func<T, TState, bool> predicate) =>
        HasValue && predicate(_value!, state) ? this : None;

    /// <summary>Returns the present value or an eagerly supplied fallback.</summary>
    /// <example>
    /// <code language="csharp">
    /// User user = option.ValueOr(User.Anonymous);
    /// </code>
    /// </example>
    /// <param name="fallback">Value returned for <c language="csharp">None</c>.</param>
    /// <returns>The contained value, or <paramref name="fallback"/> for None.</returns>
    public T ValueOr(T fallback) => HasValue ? _value! : fallback;

    /// <summary>Returns the present value or lazily creates a fallback.</summary>
    /// <example>
    /// <code language="csharp">
    /// User user = option.ValueOrElse(CreateAnonymousUser);
    /// </code>
    /// </example>
    /// <param name="fallback">Function invoked only for <c language="csharp">None</c>.</param>
    /// <returns>The contained value, or the fallback's output for None.</returns>
    public T ValueOrElse(Func<T> fallback) => HasValue ? _value! : fallback();

    /// <summary>Returns the present value or lazily creates a fallback with caller-owned state.</summary>
    /// <returns>The contained value, or the fallback's output for None.</returns>
    /// <example>
    /// <code language="csharp">
    /// User user = option.ValueOrElse(directory, static users =&gt; users.Anonymous);
    /// </code>
    /// </example>
    /// <typeparam name="TState">Caller state type.</typeparam>
    /// <param name="state">State passed unchanged to <paramref name="fallback"/>.</param>
    /// <param name="fallback">Function invoked only for <c language="csharp">None</c>.</param>
    public T ValueOrElse<TState>(TState state, Func<TState, T> fallback) =>
        HasValue ? _value! : fallback(state);

    /// <summary>Converts a value to <c language="csharp">Some</c>, or null to <c language="csharp">None</c>.</summary>
    /// <example>
    /// <code language="csharp">
    /// Option&lt;User&gt; option = nullableUser;
    /// </code>
    /// </example>
    /// <param name="value">Value to convert; null becomes <c language="csharp">None</c>.</param>
    /// <returns>Some for a non-null value; otherwise None.</returns>
    public static implicit operator Option<T>(T value) =>
        value is null ? None : Some(value);

    /// <summary>Deconstructs presence and value for positional pattern matching.</summary>
    /// <example>
    /// <code language="csharp">
    /// string text = option switch { (true, User user) =&gt; user.Name, _ =&gt; "Missing" };
    /// </code>
    /// </example>
    /// <param name="hasValue">Receives true for Some and false for None.</param>
    /// <param name="value">Receives the contained value, or default for None.</param>
    public void Deconstruct(out bool hasValue, [MaybeNull] out T value)
    {
        hasValue = HasValue;
        value = _value;
    }
}
