using MonadicTypes.Collections;
using static MonadicTypes.Architecture.Tests.Allocation.Allocations;

namespace MonadicTypes.Architecture.Tests.Allocation;

internal static partial class AllocationProbes
{
    /// <summary>
    /// Three inputs; each failure probe fails on the last, after two values have been mapped.
    /// </summary>
    private static readonly AllocationProbe[] CollectionsProbes =
    [
        new("M:MonadicTypes.Collections.ResultCollectionExtensions.SequenceToArray``2(System.ReadOnlySpan{MonadicTypes.Result{``0,``1}})",
            static () => PerCall(F.ResultsOk, static results => new ReadOnlySpan<Result<int, Error>>(results).SequenceToArray()),
            static () => PerCall(F.ResultsBad, static results => new ReadOnlySpan<Result<int, Error>>(results).SequenceToArray())),
        new("M:MonadicTypes.Collections.ResultCollectionExtensions.TraverseToArray``3(System.Collections.Generic.IReadOnlyList{``0},System.Func{``0,MonadicTypes.Result{``1,``2}})",
            static () => PerCall(F.NumberList, static numbers => numbers.TraverseToArray(static value => Result<int, Error>.Ok(value + 1))),
            static () => PerCall(F.NumberList, static numbers => numbers.TraverseToArray(static value => value < 3 ? Result<int, Error>.Ok(value) : Result<int, Error>.Fail(F.Err)))),
        new("M:MonadicTypes.Collections.ResultCollectionExtensions.TraverseToArray``3(System.ReadOnlySpan{``0},System.Func{``0,MonadicTypes.Result{``1,``2}})",
            static () => PerCall(F.Numbers, static numbers => new ReadOnlySpan<int>(numbers).TraverseToArray(static value => Result<int, Error>.Ok(value + 1))),
            static () => PerCall(F.Numbers, static numbers => new ReadOnlySpan<int>(numbers).TraverseToArray(static value => value < 3 ? Result<int, Error>.Ok(value) : Result<int, Error>.Fail(F.Err)))),
        new("M:MonadicTypes.Collections.ResultCollectionExtensions.TraverseToArray``4(System.Collections.Generic.IReadOnlyList{``0},MonadicTypes.ValueFunction{``0,MonadicTypes.Result{``1,``2},``3})",
            static () => PerCall(F.NumberList, static numbers => numbers.TraverseToArray(new ValueFunction<int, Result<int, Error>, OkInc>(default))),
            static () => PerCall(F.NumberList, static numbers => numbers.TraverseToArray(new ValueFunction<int, Result<int, Error>, OkUnderThree>(default)))),
        new("M:MonadicTypes.Collections.ResultCollectionExtensions.TraverseToArray``4(System.Collections.Generic.IReadOnlyList{``0},``1,System.Func{``0,``1,MonadicTypes.Result{``2,``3}})",
            static () => PerCall(F.NumberList, static numbers => numbers.TraverseToArray(1, static (value, step) => Result<int, Error>.Ok(value + step))),
            static () => PerCall(F.NumberList, static numbers => numbers.TraverseToArray(3, static (value, limit) => value < limit ? Result<int, Error>.Ok(value) : Result<int, Error>.Fail(F.Err)))),
        new("M:MonadicTypes.Collections.ResultCollectionExtensions.TraverseToArray``4(System.Collections.Generic.IReadOnlyList{``0},``3)",
            static () => PerCall(F.NumberList, static numbers => numbers.TraverseToArray<int, int, Error, OkInc>(default(OkInc))),
            static () => PerCall(F.NumberList, static numbers => numbers.TraverseToArray<int, int, Error, OkUnderThree>(default(OkUnderThree)))),
        new("M:MonadicTypes.Collections.ResultCollectionExtensions.TraverseToArray``4(System.ReadOnlySpan{``0},MonadicTypes.ValueFunction{``0,MonadicTypes.Result{``1,``2},``3})",
            static () => PerCall(F.Numbers, static numbers => new ReadOnlySpan<int>(numbers).TraverseToArray(new ValueFunction<int, Result<int, Error>, OkInc>(default))),
            static () => PerCall(F.Numbers, static numbers => new ReadOnlySpan<int>(numbers).TraverseToArray(new ValueFunction<int, Result<int, Error>, OkUnderThree>(default)))),
        new("M:MonadicTypes.Collections.ResultCollectionExtensions.TraverseToArray``4(System.ReadOnlySpan{``0},``1,System.Func{``0,``1,MonadicTypes.Result{``2,``3}})",
            static () => PerCall(F.Numbers, static numbers => new ReadOnlySpan<int>(numbers).TraverseToArray(1, static (value, step) => Result<int, Error>.Ok(value + step))),
            static () => PerCall(F.Numbers, static numbers => new ReadOnlySpan<int>(numbers).TraverseToArray(3, static (value, limit) => value < limit ? Result<int, Error>.Ok(value) : Result<int, Error>.Fail(F.Err)))),
        new("M:MonadicTypes.Collections.ResultCollectionExtensions.TraverseToArray``4(System.ReadOnlySpan{``0},``3)",
            static () => PerCall(F.Numbers, static numbers => new ReadOnlySpan<int>(numbers).TraverseToArray<int, int, Error, OkInc>(default(OkInc))),
            static () => PerCall(F.Numbers, static numbers => new ReadOnlySpan<int>(numbers).TraverseToArray<int, int, Error, OkUnderThree>(default(OkUnderThree)))),
    ];
}
