using MonadicTypes.Linq;
using static MonadicTypes.Architecture.Tests.Allocation.Allocations;

namespace MonadicTypes.Architecture.Tests.Allocation;

internal static partial class AllocationProbes
{
    /// <summary>
    /// Written in query syntax where the operator has one, since that is how a consumer reaches it.
    /// </summary>
    private static readonly AllocationProbe[] LinqProbes =
    [
        new("M:MonadicTypes.Linq.QueryExtensions.Select``2(MonadicTypes.Option{``0}@,System.Func{``0,``1})",
            static () => PerCall(F.Some, static option => from value in option select value + 1L),
            static () => PerCall(F.None, static option => from value in option select value + 1L)),
        new("M:MonadicTypes.Linq.QueryExtensions.Select``3(MonadicTypes.Result{``0,``1}@,System.Func{``0,``2})",
            static () => PerCall(F.Ok, static result => from value in result select value + 1L),
            static () => PerCall(F.Bad, static result => from value in result select value + 1L)),
        new("M:MonadicTypes.Linq.QueryExtensions.SelectMany``3(MonadicTypes.Option{``0}@,System.Func{``0,MonadicTypes.Option{``1}},System.Func{``0,``1,``2})",
            static () => PerCall(F.Some, static option =>
                from first in option
                from second in Option<int>.Some(first + 1)
                select first + second),
            static () => PerCall(F.None, static option =>
                from first in option
                from second in Option<int>.Some(first + 1)
                select first + second)),
        new("M:MonadicTypes.Linq.QueryExtensions.SelectMany``4(MonadicTypes.Result{``0,``1}@,System.Func{``0,MonadicTypes.Result{``2,``1}},System.Func{``0,``2,``3})",
            static () => PerCall(F.Ok, static result =>
                from first in result
                from second in Result<int, Error>.Ok(first + 1)
                select first + second),
            static () => PerCall(F.Bad, static result =>
                from first in result
                from second in Result<int, Error>.Ok(first + 1)
                select first + second)),
        new("M:MonadicTypes.Linq.QueryExtensions.Where``1(MonadicTypes.Option{``0}@,System.Func{``0,System.Boolean})",
            static () => PerCall(F.Some, static option => from value in option where value > 0 select value),
            static () => PerCall(F.None, static option => from value in option where value > 0 select value)),
    ];
}
