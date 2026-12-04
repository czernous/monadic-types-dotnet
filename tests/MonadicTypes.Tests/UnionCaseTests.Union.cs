using MonadicTypes.Cases;

namespace MonadicTypes.Tests;

/// <summary>
/// On .NET 11 a result and an option are C# unions of their case types. These switches compile without a default
/// arm only because the compiler sees the cases as exhaustive - the suite treats CS8509 as an error - so building
/// this file is itself the proof; the assertions pin which case each value is.
/// </summary>
public sealed class UnionCaseTests
{
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0072:Add missing cases", Justification = "IDE0072 in SDK 11.0.100 does not understand unions and asks for arms that cannot exist; the compiler, which does, raises no CS8509 here.")]
    private static string Shown(Result<int, string> result) => result switch
    {
        Ok<int> ok => "ok " + ok.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
        Fail<string> fail => "fail " + fail.Error,
    };

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0072:Add missing cases", Justification = "IDE0072 in SDK 11.0.100 does not understand unions and asks for arms that cannot exist; the compiler, which does, raises no CS8509 here.")]
    private static string Shown(Option<int> option) => option switch
    {
        Some<int> some => "some " + some.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
        None => "none",
    };

    [Fact]
    public void AResultMatchesTheCaseItHolds()
    {
        Assert.Equal("ok 7", Shown(Result<int, string>.Ok(7)));
        Assert.Equal("fail missing", Shown(Result<int, string>.Fail("missing")));
    }

    [Fact]
    public void AnOptionMatchesTheCaseItHolds()
    {
        Assert.Equal("some 7", Shown(Option<int>.Some(7)));
        Assert.Equal("none", Shown(Option<int>.None));
    }

    [Fact]
    public void TheDefaultOptionIsTheNoneCase() => Assert.Equal("none", Shown(default(Option<int>)));

    [Fact]
    public void AnUninitializedResultMatchesNoCase() =>
        Assert.Throws<System.Runtime.CompilerServices.SwitchExpressionException>(() => Shown(default(Result<int, string>)));

    [Fact]
    public void ACaseConvertsToItsUnion()
    {
        Result<int, string> ok = new Ok<int>(7);
        Result<int, string> fail = new Fail<string>("missing");
        Option<int> some = new Some<int>(7);
        Option<int> none = new None();

        Assert.Equal(Result<int, string>.Ok(7), ok);
        Assert.Equal(Result<int, string>.Fail("missing"), fail);
        Assert.Equal(Option<int>.Some(7), some);
        Assert.Equal(Option<int>.None, none);
    }

    [Fact]
    public void ACaseRefusesWhatItsFactoryRefuses() =>
        Assert.Throws<ArgumentNullException>(static () => Refused());

    private static Option<string> Refused() => new Some<string>(null!);

    [Fact]
    public void TheExistingMembersKeepTheirMeaning()
    {
        Option<int> some = Option<int>.Some(7);
        Result<int, string> ok = Result<int, string>.Ok(7);

        Assert.True(some.HasValue);
        Assert.False(default(Option<int>).HasValue);
        Assert.Equal(7, ok.Value);
        Assert.True(ok.TryGetValue(out int value));
        Assert.Equal(7, value);
        Assert.True(ok is (true, 7, _));
    }
}
