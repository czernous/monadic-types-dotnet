using MonadicTypes.Effects;
using static MonadicTypes.Architecture.Tests.Allocation.Allocations;

namespace MonadicTypes.Architecture.Tests.Allocation;

internal static partial class AllocationProbes
{
    /// <summary>
    /// The failure path of Effect is a throwing operation. The exception is built once in F, but the runtime
    /// still allocates its stack trace on every throw, so that figure is the cost of throwing as much as of the
    /// operator. The failure path of a Result extension is a failed receiver, which the operator passes on.
    /// </summary>
    private static readonly AllocationProbe[] EffectsProbes =
    [
        new("M:MonadicTypes.Effects.Effect.Try``2(System.Func{``0},System.Func{System.Exception,``1})",
            static () => PerCall(0, static _ => Effect.Try(static () => 42, static _ => F.Err)),
            static () => PerCall(0, static _ => Effect.Try<int, Error>(static () => throw F.Boom, static _ => F.Err))),
        new("M:MonadicTypes.Effects.Effect.Try``3(``0,System.Func{``0,``1},System.Func{System.Exception,``2})",
            static () => PerCall(0, static _ => Effect.Try(1, static step => 41 + step, static _ => F.Err)),
            static () => PerCall(0, static _ => Effect.Try<int, int, Error>(1, static _ => throw F.Boom, static _ => F.Err))),
        new("M:MonadicTypes.Effects.Effect.Try``3(System.Func{``0},System.Func{``2,``1})",
            static () => PerCall(0, static _ => Effect.Try<int, Error, InvalidOperationException>(static () => 42, static _ => F.Err)),
            static () => PerCall(0, static _ => Effect.Try<int, Error, InvalidOperationException>(static () => throw F.Boom, static _ => F.Err))),
        new("M:MonadicTypes.Effects.Effect.Try``4(``0,System.Func{``0,``1},System.Func{``3,``2})",
            static () => PerCall(0, static _ => Effect.Try<int, int, Error, InvalidOperationException>(1, static step => 41 + step, static _ => F.Err)),
            static () => PerCall(0, static _ => Effect.Try<int, int, Error, InvalidOperationException>(1, static _ => throw F.Boom, static _ => F.Err))),
        new("M:MonadicTypes.Effects.Effect.TryAsync``2(System.Func{System.Threading.Tasks.ValueTask{``0}},System.Func{System.Exception,``1})",
            static () => PerCall(0, static _ => F.Completed(Effect.TryAsync(static () => ValueTask.FromResult(42), static _ => F.Err))),
            static () => PerCall(0, static _ => F.Completed(Effect.TryAsync<int, Error>(static () => throw F.Boom, static _ => F.Err)))),
        new("M:MonadicTypes.Effects.Effect.TryAsync``3(``0,System.Func{``0,System.Threading.Tasks.ValueTask{``1}},System.Func{System.Exception,``2})",
            static () => PerCall(0, static _ => F.Completed(Effect.TryAsync(1, static step => ValueTask.FromResult(41 + step), static _ => F.Err))),
            static () => PerCall(0, static _ => F.Completed(Effect.TryAsync<int, int, Error>(1, static _ => throw F.Boom, static _ => F.Err)))),
        new("M:MonadicTypes.Effects.Effect.TryAsync``3(System.Func{System.Threading.Tasks.ValueTask{``0}},System.Func{``2,``1})",
            static () => PerCall(0, static _ => F.Completed(Effect.TryAsync<int, Error, InvalidOperationException>(static () => ValueTask.FromResult(42), static _ => F.Err))),
            static () => PerCall(0, static _ => F.Completed(Effect.TryAsync<int, Error, InvalidOperationException>(static () => throw F.Boom, static _ => F.Err)))),
        new("M:MonadicTypes.Effects.Effect.TryAsync``4(``0,System.Func{``0,System.Threading.Tasks.ValueTask{``1}},System.Func{``3,``2})",
            static () => PerCall(0, static _ => F.Completed(Effect.TryAsync<int, int, Error, InvalidOperationException>(1, static step => ValueTask.FromResult(41 + step), static _ => F.Err))),
            static () => PerCall(0, static _ => F.Completed(Effect.TryAsync<int, int, Error, InvalidOperationException>(1, static _ => throw F.Boom, static _ => F.Err)))),
        new("M:MonadicTypes.Effects.Effect.TryTaskAsync``2(System.Func{System.Threading.Tasks.Task{``0}},System.Func{System.Exception,``1})",
            static () => PerCall(0, static _ => F.Completed(Effect.TryTaskAsync(static () => F.Task42, static _ => F.Err))),
            static () => PerCall(0, static _ => F.Completed(Effect.TryTaskAsync<int, Error>(static () => throw F.Boom, static _ => F.Err)))),
        new("M:MonadicTypes.Effects.Effect.TryTaskAsync``3(System.Func{System.Threading.Tasks.Task{``0}},System.Func{``2,``1})",
            static () => PerCall(0, static _ => F.Completed(Effect.TryTaskAsync<int, Error, InvalidOperationException>(static () => F.Task42, static _ => F.Err))),
            static () => PerCall(0, static _ => F.Completed(Effect.TryTaskAsync<int, Error, InvalidOperationException>(static () => throw F.Boom, static _ => F.Err)))),
        new("M:MonadicTypes.Effects.Effect.TryTaskAsync``3(``0,System.Func{``0,System.Threading.Tasks.Task{``1}},System.Func{System.Exception,``2})",
            static () => PerCall(0, static _ => F.Completed(Effect.TryTaskAsync(F.Task42, static task => task, static _ => F.Err))),
            static () => PerCall(0, static _ => F.Completed(Effect.TryTaskAsync<Task<int>, int, Error>(F.Task42, static _ => throw F.Boom, static _ => F.Err)))),
        new("M:MonadicTypes.Effects.Effect.TryTaskAsync``4(``0,System.Func{``0,System.Threading.Tasks.Task{``1}},System.Func{``3,``2})",
            static () => PerCall(0, static _ => F.Completed(Effect.TryTaskAsync<Task<int>, int, Error, InvalidOperationException>(F.Task42, static task => task, static _ => F.Err))),
            static () => PerCall(0, static _ => F.Completed(Effect.TryTaskAsync<Task<int>, int, Error, InvalidOperationException>(F.Task42, static _ => throw F.Boom, static _ => F.Err)))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryBind``3(MonadicTypes.Result{``0,``1}@,System.Func{``0,MonadicTypes.Result{``2,``1}},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => result.TryBind(static value => Result<long, Error>.Ok(value + 1L), static _ => F.Err)),
            static () => PerCall(F.Bad, static result => result.TryBind(static value => Result<long, Error>.Ok(value + 1L), static _ => F.Err))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryBind``4(MonadicTypes.Result{``0,``1}@,``2,System.Func{``0,``2,MonadicTypes.Result{``3,``1}},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => result.TryBind(1L, static (value, step) => Result<long, Error>.Ok(value + step), static _ => F.Err)),
            static () => PerCall(F.Bad, static result => result.TryBind(1L, static (value, step) => Result<long, Error>.Ok(value + step), static _ => F.Err))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryMap``3(MonadicTypes.Result{``0,``1}@,System.Func{``0,``2},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => result.TryMap(static value => value + 1L, static _ => F.Err)),
            static () => PerCall(F.Bad, static result => result.TryMap(static value => value + 1L, static _ => F.Err))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryMap``4(MonadicTypes.Result{``0,``1}@,``2,System.Func{``0,``2,``3},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => result.TryMap(1L, static (value, step) => value + step, static _ => F.Err)),
            static () => PerCall(F.Bad, static result => result.TryMap(1L, static (value, step) => value + step, static _ => F.Err))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryMapAsync``3(MonadicTypes.Result{``0,``1}@,System.Func{``0,System.Threading.Tasks.ValueTask{``2}},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => F.Completed(result.TryMapAsync(static value => ValueTask.FromResult(value + 1L), static _ => F.Err))),
            static () => PerCall(F.Bad, static result => F.Completed(result.TryMapAsync(static value => ValueTask.FromResult(value + 1L), static _ => F.Err)))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryMapAsync``4(MonadicTypes.Result{``0,``1}@,``2,System.Func{``0,``2,System.Threading.Tasks.ValueTask{``3}},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => F.Completed(result.TryMapAsync(1L, static (value, step) => ValueTask.FromResult(value + step), static _ => F.Err))),
            static () => PerCall(F.Bad, static result => F.Completed(result.TryMapAsync(1L, static (value, step) => ValueTask.FromResult(value + step), static _ => F.Err)))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryTap``2(MonadicTypes.Result{``0,``1}@,System.Action{``0},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => result.TryTap(static _ => { }, static _ => F.Err)),
            static () => PerCall(F.Bad, static result => result.TryTap(static _ => { }, static _ => F.Err))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryTap``3(MonadicTypes.Result{``0,``1}@,``2,System.Action{``0,``2},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => result.TryTap(1, static (_, _) => { }, static _ => F.Err)),
            static () => PerCall(F.Bad, static result => result.TryTap(1, static (_, _) => { }, static _ => F.Err))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryTapAsync``2(MonadicTypes.Result{``0,``1}@,System.Func{``0,System.Threading.Tasks.ValueTask},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => F.Completed(result.TryTapAsync(static _ => ValueTask.CompletedTask, static _ => F.Err))),
            static () => PerCall(F.Bad, static result => F.Completed(result.TryTapAsync(static _ => ValueTask.CompletedTask, static _ => F.Err)))),
        new("M:MonadicTypes.Effects.ResultEffectExtensions.TryTapAsync``3(MonadicTypes.Result{``0,``1}@,``2,System.Func{``0,``2,System.Threading.Tasks.ValueTask},System.Func{System.Exception,``1})",
            static () => PerCall(F.Ok, static result => F.Completed(result.TryTapAsync(1, static (_, _) => ValueTask.CompletedTask, static _ => F.Err))),
            static () => PerCall(F.Bad, static result => F.Completed(result.TryTapAsync(1, static (_, _) => ValueTask.CompletedTask, static _ => F.Err)))),
    ];
}
