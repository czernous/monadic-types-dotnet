using MonadicTypes.Effects;

namespace MonadicTypes.Tests;

/// <summary>
/// Each effect's caller-state overload passes the caller's state to the operation, maps a thrown exception
/// exactly as its delegate form does, and skips the operation on a failure.
/// </summary>
public sealed class CallerStateOverloadTests
{
    private static readonly Result<int, string> Success = Result<int, string>.Ok(2);
    private static readonly Result<int, string> Failure = Result<int, string>.Fail("missing");

    [Fact]
    public void Try_PassesStateAndMapsAThrow()
    {
        Assert.Equal(5, Effect.Try(5, static value => value, static exception => exception.Message).Value);
        Assert.Equal("bad", Effect.Try<string, int, string>("bad", static message => throw new InvalidOperationException(message), static exception => exception.Message).Error);
        Assert.Equal("bad", Effect.Try<string, int, string, InvalidOperationException>("bad", static message => throw new InvalidOperationException(message), static exception => exception.Message).Error);
    }

    [Fact]
    public async Task TryAsync_PassesStateAndMapsAThrow()
    {
        Assert.Equal(5, (await Effect.TryAsync(5, static value => ValueTask.FromResult(value), static exception => exception.Message)).Value);
        Assert.Equal("bad", (await Effect.TryAsync<string, int, string>("bad", static message => throw new InvalidOperationException(message), static exception => exception.Message)).Error);
        Assert.Equal("bad", (await Effect.TryAsync<string, int, string, InvalidOperationException>("bad", static message => throw new InvalidOperationException(message), static exception => exception.Message)).Error);
    }

    [Fact]
    public void TryMap_TryBind_TryTap_PassStateAndSkipAFailure()
    {
        List<int> seen = [];

        Assert.Equal(12, Success.TryMap(10, static (value, offset) => value + offset, static exception => exception.Message).Value);
        Assert.Equal(12, Success.TryBind(10, static (value, offset) => Result<int, string>.Ok(value + offset), static exception => exception.Message).Value);
        Assert.Equal(Success, Success.TryTap(seen, static (value, log) => log.Add(value), static exception => exception.Message));
        Assert.Equal("missing", Failure.TryMap(10, static (value, offset) => value + offset, static exception => exception.Message).Error);
        Assert.Equal(Failure, Failure.TryTap(seen, static (value, log) => log.Add(value), static exception => exception.Message));
        Assert.Equal([2], seen);
        Assert.Equal("bad", Success.TryMap<int, string, string, int>("bad", static (_, message) => throw new InvalidOperationException(message), static exception => exception.Message).Error);
    }

    [Fact]
    public async Task TryMapAsync_TryTapAsync_PassStateAndSkipAFailure()
    {
        List<int> seen = [];

        Assert.Equal(12, (await Success.TryMapAsync(10, static (value, offset) => ValueTask.FromResult(value + offset), static exception => exception.Message)).Value);
        Assert.Equal(Success, await Success.TryTapAsync(seen, static (value, log) =>
        {
            log.Add(value);
            return ValueTask.CompletedTask;
        }, static exception => exception.Message));
        Assert.Equal("missing", (await Failure.TryMapAsync(10, static (value, offset) => ValueTask.FromResult(value + offset), static exception => exception.Message)).Error);
        Assert.Equal([2], seen);
    }
}
