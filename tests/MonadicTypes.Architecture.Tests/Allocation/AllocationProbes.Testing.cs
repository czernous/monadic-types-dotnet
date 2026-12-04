using MonadicTypes.Testing;
using static MonadicTypes.Architecture.Tests.Allocation.Allocations;

namespace MonadicTypes.Architecture.Tests.Allocation;

internal static partial class AllocationProbes
{
    /// <summary>
    /// An assertion's failure path is the failed assertion: it describes what it received and throws.
    /// </summary>
    private static readonly AllocationProbe[] TestingProbes =
    [
        new("M:MonadicTypes.Testing.MonadicAssertionException.#ctor(System.String)",
            static () => PerCall("Expected a successful Result.", static message => new MonadicAssertionException(message))),
        new("M:MonadicTypes.Testing.MonadicAssertions.ErrorOrFail``2(MonadicTypes.Result{``0,``1},System.String)",
            static () => PerCall(F.Bad, static result => result.ErrorOrFail()),
            static () => PerCall(F.Ok, static result =>
            {
                try
                {
                    return result.ErrorOrFail();
                }
                catch (MonadicAssertionException)
                {
                    return null;
                }
            })),
        new("M:MonadicTypes.Testing.MonadicAssertions.ShouldBeError``2(MonadicTypes.Result{``0,``1},System.String)",
            static () => PerCall(F.Bad, static result => result.ShouldBeError()),
            static () => PerCall(F.Ok, static result =>
            {
                try
                {
                    return result.ShouldBeError();
                }
                catch (MonadicAssertionException)
                {
                    return default;
                }
            })),
        new("M:MonadicTypes.Testing.MonadicAssertions.ShouldBeNone``1(MonadicTypes.Option{``0},System.String)",
            static () => PerCall(F.None, static option => option.ShouldBeNone()),
            static () => PerCall(F.Some, static option =>
            {
                try
                {
                    return option.ShouldBeNone();
                }
                catch (MonadicAssertionException)
                {
                    return default;
                }
            })),
        new("M:MonadicTypes.Testing.MonadicAssertions.ShouldBeOk``2(MonadicTypes.Result{``0,``1},System.String)",
            static () => PerCall(F.Ok, static result => result.ShouldBeOk()),
            static () => PerCall(F.Bad, static result =>
            {
                try
                {
                    return result.ShouldBeOk();
                }
                catch (MonadicAssertionException)
                {
                    return default;
                }
            })),
        new("M:MonadicTypes.Testing.MonadicAssertions.ShouldBeSome``1(MonadicTypes.Option{``0},System.String)",
            static () => PerCall(F.Some, static option => option.ShouldBeSome()),
            static () => PerCall(F.None, static option =>
            {
                try
                {
                    return option.ShouldBeSome();
                }
                catch (MonadicAssertionException)
                {
                    return default;
                }
            })),
        new("M:MonadicTypes.Testing.MonadicAssertions.ValueOrFail``1(MonadicTypes.Option{``0},System.String)",
            static () => PerCall(F.Some, static option => option.ValueOrFail()),
            static () => PerCall(F.None, static option =>
            {
                try
                {
                    return option.ValueOrFail();
                }
                catch (MonadicAssertionException)
                {
                    return -1;
                }
            })),
        new("M:MonadicTypes.Testing.MonadicAssertions.ValueOrFail``2(MonadicTypes.Result{``0,``1},System.String)",
            static () => PerCall(F.Ok, static result => result.ValueOrFail()),
            static () => PerCall(F.Bad, static result =>
            {
                try
                {
                    return result.ValueOrFail();
                }
                catch (MonadicAssertionException)
                {
                    return -1;
                }
            })),
    ];
}
