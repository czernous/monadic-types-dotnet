using MonadicTypes.Cases;
using static MonadicTypes.Architecture.Tests.Allocation.Allocations;

namespace MonadicTypes.Architecture.Tests.Allocation;

internal static partial class AllocationProbes
{
    /// <summary>
    /// The .NET 11 union surface. The protocol members are called through a constrained generic, as the compiler
    /// calls them from a case <see langword="switch"/>, so the probe measures the member and not a box of its own.
    /// </summary>
    private static readonly AllocationProbe[] UnionProbes =
    [
        new("M:MonadicTypes.Cases.Ok`1.#ctor(`0)",
            static () => PerCall(7, static value => new Ok<int>(value))),
        new("P:MonadicTypes.Cases.Ok`1.Value",
            static () => PerCall(new Ok<int>(7), static ok => ok.Value)),
        new("M:MonadicTypes.Cases.Fail`1.#ctor(`0)",
            static () => PerCall("missing", static error => new Fail<string>(error))),
        new("P:MonadicTypes.Cases.Fail`1.Error",
            static () => PerCall(new Fail<string>("missing"), static fail => fail.Error)),
        new("M:MonadicTypes.Cases.Some`1.#ctor(`0)",
            static () => PerCall(7, static value => new Some<int>(value))),
        new("P:MonadicTypes.Cases.Some`1.Value",
            static () => PerCall(new Some<int>(7), static some => some.Value)),
        new("M:MonadicTypes.Result`2.IUnionMembers.Create(MonadicTypes.Cases.Ok{`0})",
            static () => PerCall(7, static value => (Result<int, string>)new Ok<int>(value))),
        new("M:MonadicTypes.Result`2.IUnionMembers.Create(MonadicTypes.Cases.Fail{`1})",
            static () => PerCall("missing", static error => (Result<int, string>)new Fail<string>(error))),
        new("P:MonadicTypes.Result`2.IUnionMembers.HasValue",
            static () => PerCall(Result<int, string>.Ok(7), static result => ResultHasValue(result))),
        new("P:MonadicTypes.Result`2.IUnionMembers.Value",
            static () => PerCall(Result<int, string>.Ok(7), static result => ResultValue(result))),
        new("M:MonadicTypes.Result`2.IUnionMembers.TryGetValue(MonadicTypes.Cases.Ok{`0}@)",
            static () => PerCall(Result<int, string>.Ok(7), static result => TryOk(result))),
        new("M:MonadicTypes.Result`2.IUnionMembers.TryGetValue(MonadicTypes.Cases.Fail{`1}@)",
            static () => PerCall(Result<int, string>.Fail("missing"), static result => TryFail(result))),
        new("M:MonadicTypes.Option`1.IUnionMembers.Create(MonadicTypes.Cases.Some{`0})",
            static () => PerCall(7, static value => (Option<int>)new Some<int>(value))),
        new("M:MonadicTypes.Option`1.IUnionMembers.Create(MonadicTypes.Cases.None)",
            static () => PerCall(0, static _ => (Option<int>)new None())),
        new("P:MonadicTypes.Option`1.IUnionMembers.HasValue",
            static () => PerCall(Option<int>.Some(7), static option => OptionHasValue(option))),
        new("P:MonadicTypes.Option`1.IUnionMembers.Value",
            static () => PerCall(Option<int>.Some(7), static option => OptionValue(option))),
        new("M:MonadicTypes.Option`1.IUnionMembers.TryGetValue(MonadicTypes.Cases.Some{`0}@)",
            static () => PerCall(Option<int>.Some(7), static option => TrySome(option))),
        new("M:MonadicTypes.Option`1.IUnionMembers.TryGetValue(MonadicTypes.Cases.None@)",
            static () => PerCall(Option<int>.None, static option => TryNone(option))),
    ];

    private static bool ResultHasValue<TUnion>(TUnion union)
        where TUnion : Result<int, string>.IUnionMembers => union.HasValue;

    private static object? ResultValue<TUnion>(TUnion union)
        where TUnion : Result<int, string>.IUnionMembers => union.Value;

    private static bool OptionHasValue<TUnion>(TUnion union)
        where TUnion : Option<int>.IUnionMembers => union.HasValue;

    private static object? OptionValue<TUnion>(TUnion union)
        where TUnion : Option<int>.IUnionMembers => union.Value;

    private static bool TryOk<TUnion>(TUnion union)
        where TUnion : Result<int, string>.IUnionMembers => union.TryGetValue(out Ok<int> _);

    private static bool TryFail<TUnion>(TUnion union)
        where TUnion : Result<int, string>.IUnionMembers => union.TryGetValue(out Fail<string> _);

    private static bool TrySome<TUnion>(TUnion union)
        where TUnion : Option<int>.IUnionMembers => union.TryGetValue(out Some<int> _);

    private static bool TryNone<TUnion>(TUnion union)
        where TUnion : Option<int>.IUnionMembers => union.TryGetValue(out None _);
}
