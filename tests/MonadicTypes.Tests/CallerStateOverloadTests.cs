using System.Globalization;

namespace MonadicTypes.Tests;

/// <summary>
/// The caller-state overloads pass the caller's state to the active callback, and leave the inactive one
/// uninvoked, exactly as their delegate forms do.
/// </summary>
public sealed class CallerStateOverloadTests
{
    private static readonly Result<int, string> Success = Result<int, string>.Ok(2);
    private static readonly Result<int, string> Failure = Result<int, string>.Fail("missing");

    [Fact]
    public void ResultSwitch_PassesStateToTheActiveBranchOnly()
    {
        List<string> calls = [];

        Success.Switch(calls, static (value, log) => log.Add("ok " + value.ToString(CultureInfo.InvariantCulture)), static (error, log) => log.Add("error " + error));
        Failure.Switch(calls, static (value, log) => log.Add("ok " + value.ToString(CultureInfo.InvariantCulture)), static (error, log) => log.Add("error " + error));

        Assert.Equal(["ok 2", "error missing"], calls);
    }

    [Fact]
    public void ResultBiMap_PassesStateToTheActiveMappingOnly()
    {
        Result<int, int> mapped = Success.BiMap(10, static (value, offset) => value + offset, static (error, offset) => error.Length + offset);
        Result<int, int> failed = Failure.BiMap(10, static (value, offset) => value + offset, static (error, offset) => error.Length + offset);

        Assert.Equal(12, mapped.Value);
        Assert.Equal(17, failed.Error);
    }

    [Fact]
    public async Task ResultTapAsync_PassesStateOnSuccessAndSkipsFailure()
    {
        List<int> seen = [];

        Result<int, string> observed = await Success.TapAsync(seen, static (value, log) =>
        {
            log.Add(value);
            return ValueTask.CompletedTask;
        });
        Result<int, string> skipped = await Failure.TapAsync(seen, static (value, log) =>
        {
            log.Add(value);
            return ValueTask.CompletedTask;
        });

        Assert.Equal([2], seen);
        Assert.Equal(Success, observed);
        Assert.Equal(Failure, skipped);
    }

    [Fact]
    public void OptionSwitch_PassesStateToTheActiveActionOnly()
    {
        List<string> calls = [];

        Option<int>.Some(3).Switch(calls, static (value, log) => log.Add("some " + value.ToString(CultureInfo.InvariantCulture)), static log => log.Add("none"));
        Option<int>.None.Switch(calls, static (value, log) => log.Add("some " + value.ToString(CultureInfo.InvariantCulture)), static log => log.Add("none"));

        Assert.Equal(["some 3", "none"], calls);
    }

    [Fact]
    public void OptionMapNullable_PassesStateAndTreatsNullAsNone()
    {
        string[] names = ["zero", "one"];

        Option<string> found = Option<int>.Some(1).MapNullable(names, static (index, table) => index < table.Length ? table[index] : null);
        Option<string> missing = Option<int>.Some(5).MapNullable(names, static (index, table) => index < table.Length ? table[index] : null);

        Assert.Equal("one", found.Value);
        Assert.True(missing.IsNone);
        Assert.True(Option<int>.None.MapNullable(names, static (_, _) => "never").IsNone);
    }

    [Fact]
    public void OptionMapNullableValue_PassesStateAndTreatsNoValueAsNone()
    {
        Option<int> doubled = Option<int>.Some(4).MapNullableValue(2, static (value, factor) => value > 0 ? value * factor : (int?)null);
        Option<int> dropped = Option<int>.Some(-1).MapNullableValue(2, static (value, factor) => value > 0 ? value * factor : (int?)null);

        Assert.Equal(8, doubled.Value);
        Assert.True(dropped.IsNone);
        Assert.True(Option<int>.None.MapNullableValue(2, static (_, _) => (int?)1).IsNone);
    }

    [Fact]
    public void OptionToResult_PassesStateToTheFactoryOnlyForNone()
    {
        Result<int, string> present = Option<int>.Some(7).ToResult("order-7", static id => $"{id} was not found");
        Result<int, string> absent = Option<int>.None.ToResult("order-7", static id => $"{id} was not found");

        Assert.Equal(7, present.Value);
        Assert.Equal("order-7 was not found", absent.Error);
    }
}
