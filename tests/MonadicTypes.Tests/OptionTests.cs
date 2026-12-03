using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Vogen;

namespace MonadicTypes.Tests;

public class OptionTests
{
    [Fact]
    public void Tap_InvokesOnlyForSomeAndReturnsOriginalOption()
    {
        int observed = 0;
        Option<int> some = Option<int>.Some(4).Tap(value => observed = value);
        Option<int> none = Option<int>.None.Tap(_ => observed = 99);

        Assert.Equal(4, observed);
        Assert.Equal(4, some.Value);
        Assert.True(none.IsNone);
    }

    [Fact]
    public void Tap_OnNone_DoesNotInspectTheCallback_LikeEveryOtherCompositionOperator()
    {
        // Composition operators do not null-check their callbacks (coding-style section 8); Result.Tap on a
        // failure ignores a null action, and Option.Tap on None must behave the same way.
        Assert.Null(Record.Exception(static () => Option<int>.None.Tap(action: null!)));
        Assert.Null(Record.Exception(static () => Option<int>.None.Tap(1, action: null!)));
        Assert.Null(Record.Exception(static () => Result<int, string>.Fail("x").Tap(action: null!)));
    }

    [Fact]
    public void Tap_SupportsCallerStateAndStructCallable()
    {
        int observed = 0;
        Option<int> result = Option<int>.Some(4)
            .Tap(3, (value, increment) => observed = value + increment)
            .Tap(new RecordValue());

        Assert.Equal(7, observed);
        Assert.Equal(4, result.Value);
    }

    private readonly struct RecordValue : IValueAction<int>
    {
        public void Invoke(int value)
        {
        }
    }

    [Fact]
    public void Zip_CombinesPresentValuesAndPropagatesNone()
    {
        Option<(int First, string Second)> combined = Option<int>.Some(4)
            .Zip(Option<string>.Some("value"));

        Assert.Equal((4, "value"), combined.Value);
        Assert.True(Option<int>.None.Zip(Option<string>.Some("value")).IsNone);
        Assert.True(Option<int>.Some(4).Zip(Option<string>.None).IsNone);
    }

    [Fact]
    public void NullableProjection_ComposesThroughBindForReferenceAndValueTypes()
    {
        Option<string> present = Option<string>.Some("person");

        _ = Assert.Throws<ArgumentNullException>(() => present.Map(static _ => (Guid?)null));
        Assert.True(present.Bind(static _ => Option.FromNullable((Guid?)null)).IsNone);
        Assert.True(present.Bind(static _ => Option.FromNullable((string?)null)).IsNone);
        Assert.Equal(42, present.Bind(static _ => Option.FromNullable((int?)42)).Value);
        Assert.True(Option<string>.None.Bind(static _ => Option.FromNullable((Guid?)null)).IsNone);
    }

    [Fact]
    public void MapNullable_FoldsNullReferenceAndValueProjectionsIntoNone()
    {
        Option<NullableProjectionSource> source = Option<NullableProjectionSource>.Some(
            new NullableProjectionSource("name", Nickname: null, UserId: null));

        Option<string> nickname = source.MapNullable(static value => value.Nickname);
        Option<Guid> userId = source.MapNullableValue(static value => value.UserId);

        Assert.True(nickname.IsNone);
        Assert.True(userId.IsNone);
    }

    [Fact]
    public void MapNullable_PreservesPresentReferenceAndValueProjections()
    {
        Guid id = Guid.NewGuid();
        Option<NullableProjectionSource> source = Option<NullableProjectionSource>.Some(
            new NullableProjectionSource("name", "nickname", id));

        Assert.Equal("name", source.MapNullable(static value => value.Name).Value);
        Assert.Equal(id, source.MapNullableValue(static value => value.UserId).Value);
    }

    [Fact]
    public void Default_IsNone()
    {
        Option<int> option = default;

        Assert.True(option.IsNone);
        _ = Assert.Throws<InvalidOperationException>(() => option.Value);
    }

    [Fact]
    public void None_EqualityDoesNotInspectInactiveValue()
    {
        Option<GeneratedValueObjectLike> first = Option<GeneratedValueObjectLike>.None;
        Option<GeneratedValueObjectLike> second = Option<GeneratedValueObjectLike>.None;

        Assert.True(first == second);
        Assert.True(first.Equals(second));
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void None_EqualitySupportsGeneratedValueObjects()
    {
        Option<GeneratedIdentifier> first = Option<GeneratedIdentifier>.None;
        Option<GeneratedIdentifier> second = Option<GeneratedIdentifier>.None;

        GeneratedIdentifier identifier = GeneratedIdentifier.From(42);
        Option<GeneratedIdentifier> some = Option<GeneratedIdentifier>.Some(identifier);
        Option<GeneratedIdentifier> equalSome = Option<GeneratedIdentifier>.Some(identifier);

        Assert.True(first == second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.True(some == equalSome);
        Assert.Equal(some.GetHashCode(), equalSome.GetHashCode());
        Assert.NotEqual(first, some);
    }

    [Fact]
    public void Some_RejectsNull() => _ = Assert.Throws<ArgumentNullException>(() => Option<string>.Some(null!));

    [Fact]
    public void NullImplicitConversion_ProducesNone()
    {
        Option<string> option = null!;

        Assert.True(option.IsNone);
    }

    [Fact]
    public void Deconstruct_ExposesPresenceAndValue()
    {
        Option<int>.Some(42).Deconstruct(out bool hasValue, out int value);
        Option<int>.None.Deconstruct(out bool hasNoValue, out int missingValue);

        Assert.True(hasValue);
        Assert.Equal(42, value);
        Assert.False(hasNoValue);
        Assert.Equal(default, missingValue);
    }

    [Fact]
    public void PositionalPattern_MatchesSomeAndNone()
    {
        Option<int> some = Option<int>.Some(42);
        Option<int> none = Option<int>.None;

        int someValue = some switch
        {
            (true, int value) => value,
            (false, _) => -1,
        };
        int noneValue = none switch
        {
            (true, int value) => value,
            (false, _) => -1,
        };

        Assert.Equal(42, someValue);
        Assert.Equal(-1, noneValue);
    }

    [Fact]
    public void NullableBridges_PreserveReferenceAndValuePresence()
    {
        Option<string> reference = Option.FromNullable("value");
        Option<string> noReference = Option.FromNullable<string>(value: null);
        Option<int> value = Option.FromNullable((int?)42);
        Option<int> noValue = Option.FromNullable((int?)null);

        Assert.Equal("value", reference.ToNullable());
        Assert.Null(noReference.ToNullable());
        Assert.Equal(42, value.ToNullableValue());
        Assert.Null(noValue.ToNullableValue());
    }

    [Fact]
    public void MapBindFilter_Compose()
    {
        Option<string> option = Option<int>.Some(20)
            .Map(static value => value * 2)
            .Filter(static value => value > 10)
            .Bind(static value => Option<string>.Some(
                value.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal("40", option.Value);
    }

    [Fact]
    public void ValueOrElse_IsLazyForSome()
    {
        bool invoked = false;
        int value = Option<int>.Some(5).ValueOrElse(() =>
        {
            invoked = true;
            return 10;
        });

        Assert.Equal(5, value);
        Assert.False(invoked);
    }

    [Fact]
    public void Switch_InvokesExactlyOneActiveBranch()
    {
        int someCalls = 0;
        int noneCalls = 0;

        Option<int>.Some(5).Switch(
            _ => someCalls++,
            () => noneCalls++);
        Option<int>.None.Switch(
            _ => someCalls++,
            () => noneCalls++);

        Assert.Equal(1, someCalls);
        Assert.Equal(1, noneCalls);
    }

    [Fact]
    public void StructCallables_MapAndBindWithoutDelegates()
    {
        Option<int> source = Option<int>.Some(5);

        Option<long> mapped = source.Map<long, Widen>(default(Widen));
        Option<long> bound = source.Bind<long, WidenOption>(default(WidenOption));

        Assert.Equal(6L, mapped.Value);
        Assert.Equal(6L, bound.Value);
    }

    [Fact]
    public void StructCallables_AreNotInvokedForNone()
    {
        Option<int> source = Option<int>.None;

        Option<int> mapped = source.Map<int, ThrowingMap>(default(ThrowingMap));

        Assert.True(mapped.IsNone);
    }

    [Fact]
    public void StateOverloads_PassStateWithoutCapturedClosures()
    {
        Option<int> source = Option<int>.Some(5);

        Option<long> mapped = source.Map(2L, static (value, state) => value + state);
        Option<long> bound = source.Bind(2L, static (value, state) => Option<long>.Some(value + state));
        Option<int> filtered = source.Filter(4, static (value, minimum) => value > minimum);

        Assert.Equal(7L, mapped.Value);
        Assert.Equal(7L, bound.Value);
        Assert.Equal(5, filtered.Value);
    }

    [Fact]
    public void Match_StateAndStructCallablesAvoidCaptures()
    {
        int stateSome = Option<int>.Some(5).Match(
            2,
            static (value, increment) => value + increment,
            static increment => -increment);
        int stateNone = Option<int>.None.Match(
            2,
            static (value, increment) => value + increment,
            static increment => -increment);
        int callableSome = Option<int>.Some(5).Match<int, WidenInt, Missing>(default, default);
        int callableNone = Option<int>.None.Match<int, WidenInt, Missing>(default, default);

        Assert.Equal(7, stateSome);
        Assert.Equal(-2, stateNone);
        Assert.Equal(6, callableSome);
        Assert.Equal(-1, callableNone);
    }

    private readonly struct Widen : IValueFunction<int, long>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long Invoke(int value) => value + 1L;
    }

    private readonly struct WidenOption : IValueFunction<int, Option<long>>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Option<long> Invoke(int value) => Option<long>.Some(value + 1L);
    }

    private readonly struct WidenInt : IValueFunction<int, int>
    {
        public int Invoke(int value) => value + 1;
    }

    private readonly struct Missing : IValueFunction<Unit, int>
    {
        public int Invoke(Unit value) => -1;
    }

    private readonly struct ThrowingMap : IValueFunction<int, int>
    {
        public int Invoke(int value) => throw new InvalidOperationException();
    }

    private sealed record NullableProjectionSource(string Name, string? Nickname, Guid? UserId);

    private readonly struct GeneratedValueObjectLike : IEquatable<GeneratedValueObjectLike>
    {
        public bool Equals(GeneratedValueObjectLike other) => false;

        public override bool Equals(object? obj) => false;

        [SuppressMessage("Minor Code Smell", "S3877:Exceptions should not be thrown from unexpected methods", Justification = "The test double proves the code under test never hashes an inactive payload; a hash call is the failure being detected.")]
        public override int GetHashCode() => throw new InvalidOperationException("Uninitialized value object.");
    }
}

#pragma warning disable MA0097 // Vogen owns the generated comparison surface.
[ValueObject<int>(conversions: Conversions.None)]
[SuppressMessage("Usage", "AddValidationMethod:Add validation method", Justification = "Vogen refactoring hint: the fixture deliberately accepts every int, so there is nothing to validate or normalize.")]
[SuppressMessage("Usage", "AddNormalizeInputMethod:Add normalize input method", Justification = "Vogen refactoring hint: the fixture deliberately accepts every int, so there is nothing to validate or normalize.")]
internal readonly partial struct GeneratedIdentifier;
#pragma warning restore MA0097
