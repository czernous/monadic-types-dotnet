using MonadicTypes.Cases;

namespace MonadicTypes.Architecture.Tests.Allocation;

/// <summary>
/// Matching a result or an option on its case types, and building one from a case, allocates nothing: a case-type
/// <see langword="switch"/> lowers to the explicit <c language="csharp">TryGetValue(out Case)</c> calls, never to the
/// boxing <c language="csharp">IUnion.Value</c> (docs/adr/0006-success-paths-allocate-zero-bytes.md). The union members
/// exist only on net11.0, outside the net10.0 manifest the budget table is keyed by, so they are held here instead.
/// </summary>
public sealed class UnionCaseAllocationTests
{
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0072:Add missing cases", Justification = "IDE0072 in SDK 11.0.100 does not understand unions and asks for arms that cannot exist; the compiler, which does, raises no CS8509 here.")]
    private static int Matched(Result<int, string> result) => result switch
    {
        Ok<int> ok => ok.Value,
        Fail<string> fail => fail.Error.Length,
    };

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0072:Add missing cases", Justification = "IDE0072 in SDK 11.0.100 does not understand unions and asks for arms that cannot exist; the compiler, which does, raises no CS8509 here.")]
    private static int Matched(Option<int> option) => option switch
    {
        Some<int> some => some.Value,
        None => -1,
    };

    [Fact]
    public void MatchingAResultOnItsCasesAllocatesNothing()
    {
        Assert.Equal(0, Allocations.PerCall(Result<int, string>.Ok(7), static result => Matched(result)));
        Assert.Equal(0, Allocations.PerCall(Result<int, string>.Fail("missing"), static result => Matched(result)));
    }

    [Fact]
    public void MatchingAnOptionOnItsCasesAllocatesNothing()
    {
        Assert.Equal(0, Allocations.PerCall(Option<int>.Some(7), static option => Matched(option)));
        Assert.Equal(0, Allocations.PerCall(Option<int>.None, static option => Matched(option)));
    }

    [Fact]
    public void BuildingFromACaseAllocatesNothing()
    {
        Assert.Equal(0, Allocations.PerCall(7, static value => (Result<int, string>)new Ok<int>(value)));
        Assert.Equal(0, Allocations.PerCall("missing", static error => (Result<int, string>)new Fail<string>(error)));
        Assert.Equal(0, Allocations.PerCall(7, static value => (Option<int>)new Some<int>(value)));
        Assert.Equal(0, Allocations.PerCall(0, static _ => (Option<int>)new None()));
    }
}
