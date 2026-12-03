using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace MonadicTypes.Tests;

public class ResultTests
{
    [Fact]
    public void ValueAction_CarriesStateWithoutADelegate()
    {
        Counter counter = new();
        var action = new ValueAction<int, AddToCounter>(new AddToCounter(counter));

        Result<int, string> result = Result<int, string>.Ok(5).Tap(action);

        Assert.True(result.IsSuccess);
        Assert.Equal(5, counter.Value);
    }

    [Fact]
    public void Equality_OnlyInspectsTheActiveCase()
    {
        Result<GeneratedValueObjectLike, string> firstFailure = Result<GeneratedValueObjectLike, string>.Fail("invalid");
        Result<GeneratedValueObjectLike, string> secondFailure = Result<GeneratedValueObjectLike, string>.Fail("invalid");
        Result<int, GeneratedValueObjectLike> firstSuccess = Result<int, GeneratedValueObjectLike>.Ok(42);
        Result<int, GeneratedValueObjectLike> secondSuccess = Result<int, GeneratedValueObjectLike>.Ok(42);

        Assert.True(firstFailure == secondFailure);
        Assert.True(firstSuccess == secondSuccess);
        Assert.Equal(firstFailure.GetHashCode(), secondFailure.GetHashCode());
        Assert.Equal(firstSuccess.GetHashCode(), secondSuccess.GetHashCode());
    }

    [Fact]
    public void Default_IsUninitializedRatherThanFailure()
    {
        Result<int, string> result = default;

        Assert.False(result.IsInitialized);
        Assert.False(result.IsSuccess);
        Assert.False(result.IsFailure);
        _ = Assert.Throws<InvalidOperationException>(() => result.Match(static value => value, static _ => 0));
    }

    [Fact]
    public void Ok_ExposesOnlyValue()
    {
        Result<int, string> result = Result<int, string>.Ok(42);

        Assert.True(result.IsInitialized);
        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        _ = Assert.Throws<InvalidOperationException>(() => result.Error);
    }

    [Fact]
    public void Fail_ExposesOnlyError()
    {
        Result<int, string> result = Result<int, string>.Fail("invalid");

        Assert.True(result.IsFailure);
        Assert.Equal("invalid", result.Error);
        _ = Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Deconstruct_ExposesOnlyTheActiveCase()
    {
        Result<int, string>.Ok(42).Deconstruct(
            out bool isSuccess,
            out int value,
            out string? successError);
        Result<int, string>.Fail("invalid").Deconstruct(
            out bool isFailureSuccess,
            out int failureValue,
            out string? error);

        Assert.True(isSuccess);
        Assert.Equal(42, value);
        Assert.Null(successError);
        Assert.False(isFailureSuccess);
        Assert.Equal(default, failureValue);
        Assert.Equal("invalid", error);
    }

    [Fact]
    public void Deconstruct_RejectsUninitializedResult()
    {
        Result<int, string> result = default;

        _ = Assert.Throws<InvalidOperationException>(() => result.Deconstruct(out _, out _, out _));
    }

    [Fact]
    [SuppressMessage("Style", "IDE0072:Add missing cases to switch expression", Justification = "The test proves positional patterns over the success flag are exhaustive without a discard arm; adding one would hide that.")]
    public void PositionalPattern_MatchesSuccessAndErrorProperties()
    {
        Result<int, PatternError> success = Result<int, PatternError>.Ok(42);
        Result<int, PatternError> failure = Result<int, PatternError>.Fail(new PatternError("missing"));

        string successText = success switch
        {
            (true, int value, _) => value.ToString(System.Globalization.CultureInfo.InvariantCulture),
            (false, _, PatternError error) => error.Code,
        };
        string failureText = failure switch
        {
            (false, _, { Code: "missing" }) => "matched",
            (false, _, PatternError error) => error.Code,
            (true, _, _) => "success",
        };

        Assert.Equal("42", successText);
        Assert.Equal("matched", failureText);
    }

    [Fact]
    public void MapBindEnsure_ComposeWithoutChangingFailureType()
    {
        Result<string, string> result = Result<int, string>.Ok(20)
            .Map(static value => value * 2)
            .Ensure(static value => value > 10, static _ => "too-small")
            .Bind(static value => Result<string, string>.Ok(
                value.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal("40", result.Value);
    }

    [Fact]
    public void MapError_ChangesOnlyFailureType()
    {
        Result<int, int> result = Result<int, string>.Fail("invalid")
            .MapError(static error => error.Length);

        Assert.Equal(7, result.Error);
    }

    [Fact]
    public void Recover_ReplacesFailure()
    {
        Result<int, string> result = Result<int, string>.Fail("missing")
            .Recover(static _ => Result<int, string>.Ok(7));

        Assert.Equal(7, result.Value);
    }

    [Fact]
    public void Recover_CallerStateAvoidsCaptureAndPreservesBranches()
    {
        Result<int, string> success = Result<int, string>.Ok(7);
        Result<int, string> failure = Result<int, string>.Fail("missing");

        Result<int, string> recovered = failure.Recover(
            42,
            static (error, fallback) => Result<int, string>.Ok(error.Length + fallback));
        Result<int, string> unchanged = success.Recover(
            42,
            static (_, _) => throw new InvalidOperationException());

        Assert.Equal(49, recovered.Value);
        Assert.Equal(7, unchanged.Value);
        _ = Assert.Throws<InvalidOperationException>(() => default(Result<int, string>).Recover(
            42,
            static (_, _) => Result<int, string>.Ok(0)));
    }

    [Fact]
    public void ValueOrElse_CallerStateAvoidsCaptureAndPreservesBranches()
    {
        Result<int, string> success = Result<int, string>.Ok(7);
        Result<int, string> failure = Result<int, string>.Fail("missing");

        int recovered = failure.ValueOrElse(42, static (error, fallback) => error.Length + fallback);
        int unchanged = success.ValueOrElse(42, static (_, _) => throw new InvalidOperationException());

        Assert.Equal(49, recovered);
        Assert.Equal(7, unchanged);
        _ = Assert.Throws<InvalidOperationException>(() => default(Result<int, string>).ValueOrElse(
            42,
            static (_, _) => 0));
    }

    [Fact]
    public void TryGetMethods_ReturnOnlyActiveCase()
    {
        Result<int, string> result = Result<int, string>.Ok(5);

        Assert.True(result.TryGetValue(out int value));
        Assert.Equal(5, value);
        Assert.False(result.TryGetError(out string? error));
        Assert.Null(error);
    }

    [Fact]
    public void StructCallableMap_SupportsSameAndDifferentResultTypes()
    {
        Result<int, string> source = Result<int, string>.Ok(5);

        Result<int, string> sameType = source.Map(default(Increment));
        Result<long, string> differentType = source.Map<long, Widen>(default(Widen));

        Assert.Equal(6, sameType.Value);
        Assert.Equal(6L, differentType.Value);
    }

    [Fact]
    public void StructCallableMap_DoesNotInvokeForFailure()
    {
        Result<int, string> source = Result<int, string>.Fail("invalid");

        Result<int, string> result = source.Map(default(ThrowingMap));

        Assert.Equal("invalid", result.Error);
    }

    [Fact]
    public void StructCallableBind_SupportsSameAndDifferentResultTypes()
    {
        Result<int, string> source = Result<int, string>.Ok(5);

        Result<int, string> sameType = source.Bind(default(IncrementResult));
        Result<long, string> differentType = source.Bind<long, WidenResult>(default(WidenResult));

        Assert.Equal(6, sameType.Value);
        Assert.Equal(6L, differentType.Value);
    }

    [Fact]
    public void StructCallableMatch_SelectsActiveCase()
    {
        Result<int, string> success = Result<int, string>.Ok(5);
        Result<int, string> failure = Result<int, string>.Fail("invalid");

        Assert.Equal(6, success.Match<int, Increment, ErrorLength>(default, default));
        Assert.Equal(7, failure.Match<int, Increment, ErrorLength>(default, default));
    }

    [Fact]
    public void Switch_InvokesExactlyOneActiveBranch()
    {
        int successes = 0;
        int failures = 0;

        Result<int, string>.Ok(5).Switch(
            _ => successes++,
            _ => failures++);
        Result<int, string>.Fail("invalid").Switch(
            _ => successes++,
            _ => failures++);

        Assert.Equal(1, successes);
        Assert.Equal(1, failures);
    }

    [Fact]
    public void Switch_ThrowsForUninitializedResult()
    {
        Result<int, string> result = default;

        _ = Assert.Throws<InvalidOperationException>(() =>
            result.Switch(static _ => { }, static _ => { }));
    }

    [Fact]
    public void StateOverloads_PassStateWithoutCapturedClosures()
    {
        Result<int, string> source = Result<int, string>.Ok(5);

        Result<long, string> mapped = source.Map(2L, static (value, state) => value + state);
        Result<long, string> bound = source.Bind(2L, static (value, state) => Result<long, string>.Ok(value + state));
        Result<int, string> ensured = source.Ensure(
            4,
            static (value, minimum) => value > minimum,
            static (_, minimum) => string.Create(CultureInfo.InvariantCulture, $"less-than-{minimum}"));
        Result<int, int> mappedError = Result<int, string>.Fail("invalid")
            .MapError(2, static (error, multiplier) => error.Length * multiplier);
        int matchedSuccess = source.Match(
            2,
            static (value, increment) => value + increment,
            static (error, increment) => error.Length + increment);
        int matchedFailure = Result<int, string>.Fail("invalid").Match(
            2,
            static (value, increment) => value + increment,
            static (error, increment) => error.Length + increment);

        Assert.Equal(7L, mapped.Value);
        Assert.Equal(7L, bound.Value);
        Assert.Equal(5, ensured.Value);
        Assert.Equal(14, mappedError.Error);
        Assert.Equal(7, matchedSuccess);
        Assert.Equal(9, matchedFailure);
    }

    [Fact]
    public void TapError_StateOverloadPassesObserverWithoutClosure()
    {
        Result<int, string> source = Result<int, string>.Fail("invalid");
        List<string> observed = [];

        Result<int, string> returned = source.TapError(
            observed,
            static (error, errors) => errors.Add(error));

        Assert.Equal(["invalid"], observed);
        Assert.Equal(source, returned);
    }

    private readonly struct Increment : IValueFunction<int, int>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Invoke(int value) => value + 1;
    }

    private readonly struct Widen : IValueFunction<int, long>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long Invoke(int value) => value + 1L;
    }

    private readonly struct ThrowingMap : IValueFunction<int, int>
    {
        public int Invoke(int value) => throw new InvalidOperationException();
    }

    private readonly struct IncrementResult : IValueFunction<int, Result<int, string>>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<int, string> Invoke(int value) => Result<int, string>.Ok(value + 1);
    }

    private readonly struct WidenResult : IValueFunction<int, Result<long, string>>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<long, string> Invoke(int value) => Result<long, string>.Ok(value + 1L);
    }

    private readonly struct ErrorLength : IValueFunction<string, int>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Invoke(string value) => value.Length;
    }

    private readonly struct AddToCounter(Counter counter) : IValueAction<int>
    {
        public void Invoke(int value) => counter.Value += value;
    }

    private readonly struct GeneratedValueObjectLike : IEquatable<GeneratedValueObjectLike>
    {
        public bool Equals(GeneratedValueObjectLike other) => false;

        public override bool Equals(object? obj) => false;

        [SuppressMessage("Minor Code Smell", "S3877:Exceptions should not be thrown from unexpected methods", Justification = "The test double proves the code under test never hashes an inactive payload; a hash call is the failure being detected.")]
        public override int GetHashCode() => throw new InvalidOperationException("Uninitialized value object.");
    }

    private sealed class Counter
    {
        public int Value { get; set; }
    }

    private sealed record PatternError(string Code);

}
