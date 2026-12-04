using static MonadicTypes.Architecture.Tests.Allocation.Allocations;

namespace MonadicTypes.Architecture.Tests.Allocation;

internal static partial class AllocationProbes
{
    private static readonly AllocationProbe[] CoreProbes =
    [
        new("M:MonadicTypes.IValueAction`1.Invoke(`0)",
            static () => PerCall(42, static value => Through.Action(default(Nop), value))),
        new("M:MonadicTypes.IValueFunction`2.Invoke(`0)",
            static () => PerCall(42, static value => Through.Function(default(Inc), value))),
        new("M:MonadicTypes.Option.FromNullable``1(System.Nullable{``0})",
            static () => PerCall((int?)42, static value => Option.FromNullable(value)),
            static () => PerCall((int?)null, static value => Option.FromNullable(value))),
        new("M:MonadicTypes.Option.FromNullable``1(``0)",
            static () => PerCall("value", static value => Option.FromNullable(value)),
            static () => PerCall((string?)null, static value => Option.FromNullable(value))),


        new("M:MonadicTypes.OptionNullableExtensions.ToNullable``1(MonadicTypes.Option{``0}@)",
            static () => PerCall(F.SomeText, static option => option.ToNullable()),
            static () => PerCall(F.NoText, static option => option.ToNullable())),
        new("M:MonadicTypes.OptionNullableExtensions.ToNullableValue``1(MonadicTypes.Option{``0}@)",
            static () => PerCall(F.Some, static option => option.ToNullableValue()),
            static () => PerCall(F.None, static option => option.ToNullableValue())),
        new("M:MonadicTypes.Unit.ToString",
            static () => PerCall(Unit.Value, static unit => unit.ToString())),
        new("P:MonadicTypes.Unit.Value",
            static () => PerCall(0, static _ => Unit.Value)),
        new("M:MonadicTypes.ValueAction`2.#ctor(`1)",
            static () => PerCall(0, static _ => new ValueAction<int, Nop>(default))),
        new("M:MonadicTypes.ValueAction`2.Invoke(`0)",
            static () => PerCall(new ValueAction<int, Nop>(default), static action =>
            {
                action.Invoke(42);
                return action;
            })),
        new("M:MonadicTypes.ValueFunction`3.#ctor(`2)",
            static () => PerCall(0, static _ => new ValueFunction<int, int, Inc>(default))),
        new("M:MonadicTypes.ValueFunction`3.Invoke(`0)",
            static () => PerCall(new ValueFunction<int, int, Inc>(default), static function => function.Invoke(42))),
    ];

    private static readonly AllocationProbe[] OptionProbes =
    [
        new("M:MonadicTypes.Option`1.Bind``1(System.Func{`0,MonadicTypes.Option{``0}})",
            static () => PerCall(F.Some, static option => option.Bind(static value => Option<long>.Some(value + 1L))),
            static () => PerCall(F.None, static option => option.Bind(static value => Option<long>.Some(value + 1L)))),
        new("M:MonadicTypes.Option`1.Bind``2(MonadicTypes.ValueFunction{`0,MonadicTypes.Option{``0},``1})",
            static () => PerCall(F.Some, static option => option.Bind(new ValueFunction<int, Option<int>, SomeInc>(default))),
            static () => PerCall(F.None, static option => option.Bind(new ValueFunction<int, Option<int>, SomeInc>(default)))),
        new("M:MonadicTypes.Option`1.Bind``2(``0,System.Func{`0,``0,MonadicTypes.Option{``1}})",
            static () => PerCall(F.Some, static option => option.Bind(1, static (value, step) => Option<int>.Some(value + step))),
            static () => PerCall(F.None, static option => option.Bind(1, static (value, step) => Option<int>.Some(value + step)))),
        new("M:MonadicTypes.Option`1.Bind``2(``1)",
            static () => PerCall(F.Some, static option => option.Bind<int, SomeInc>(default(SomeInc))),
            static () => PerCall(F.None, static option => option.Bind<int, SomeInc>(default(SomeInc)))),
        new("M:MonadicTypes.Option`1.Deconstruct(System.Boolean@,`0@)",
            static () => PerCall(F.Some, static option =>
            {
                (bool present, int value) = option;
                return present ? value : 0;
            }),
            static () => PerCall(F.None, static option =>
            {
                (bool present, int value) = option;
                return present ? value : 0;
            })),
        new("M:MonadicTypes.Option`1.Equals(MonadicTypes.Option{`0})",
            static () => PerCall(F.SomeText, static option => option.Equals(F.SomeText)),
            static () => PerCall(F.NoText, static option => option.Equals(Option<string>.None))),
        new("M:MonadicTypes.Option`1.Filter(System.Func{`0,System.Boolean})",
            static () => PerCall(F.Some, static option => option.Filter(static value => value > 0)),
            static () => PerCall(F.None, static option => option.Filter(static value => value > 0))),
        new("M:MonadicTypes.Option`1.Filter``1(``0,System.Func{`0,``0,System.Boolean})",
            static () => PerCall(F.Some, static option => option.Filter(0, static (value, floor) => value > floor)),
            static () => PerCall(F.None, static option => option.Filter(0, static (value, floor) => value > floor))),
        new("M:MonadicTypes.Option`1.GetHashCode",
            static () => PerCall(F.SomeText, static option => option.GetHashCode()),
            static () => PerCall(F.NoText, static option => option.GetHashCode())),
        new("P:MonadicTypes.Option`1.HasValue",
            static () => PerCall(F.Some, static option => option.HasValue),
            static () => PerCall(F.None, static option => option.HasValue)),
        new("P:MonadicTypes.Option`1.IsNone",
            static () => PerCall(F.Some, static option => option.IsNone),
            static () => PerCall(F.None, static option => option.IsNone)),
        new("P:MonadicTypes.Option`1.IsSome",
            static () => PerCall(F.Some, static option => option.IsSome),
            static () => PerCall(F.None, static option => option.IsSome)),
        new("M:MonadicTypes.Option`1.Map``1(System.Func{`0,``0})",
            static () => PerCall(F.Some, static option => option.Map(static value => value + 1)),
            static () => PerCall(F.None, static option => option.Map(static value => value + 1))),
        new("M:MonadicTypes.Option`1.Map``2(MonadicTypes.ValueFunction{`0,``0,``1})",
            static () => PerCall(F.Some, static option => option.Map(new ValueFunction<int, int, Inc>(default))),
            static () => PerCall(F.None, static option => option.Map(new ValueFunction<int, int, Inc>(default)))),
        new("M:MonadicTypes.Option`1.Map``2(``0,System.Func{`0,``0,``1})",
            static () => PerCall(F.Some, static option => option.Map(1, static (value, step) => value + step)),
            static () => PerCall(F.None, static option => option.Map(1, static (value, step) => value + step))),
        new("M:MonadicTypes.Option`1.Map``2(``1)",
            static () => PerCall(F.Some, static option => option.Map<int, Inc>(default(Inc))),
            static () => PerCall(F.None, static option => option.Map<int, Inc>(default(Inc)))),
        new("M:MonadicTypes.Option`1.MapNullable``1(System.Func{`0,``0})",
            static () => PerCall(F.SomeText, static option => option.MapNullable(static value => value)),
            static () => PerCall(F.NoText, static option => option.MapNullable(static value => value))),
        new("M:MonadicTypes.Option`1.MapNullable``2(``0,System.Func{`0,``0,``1})",
            static () => PerCall(F.SomeText, static option => option.MapNullable(1, static (value, _) => value)),
            static () => PerCall(F.NoText, static option => option.MapNullable(1, static (value, _) => value))),
        new("M:MonadicTypes.Option`1.MapNullableValue``1(System.Func{`0,System.Nullable{``0}})",
            static () => PerCall(F.Some, static option => option.MapNullableValue(static value => (int?)value)),
            static () => PerCall(F.None, static option => option.MapNullableValue(static value => (int?)value))),
        new("M:MonadicTypes.Option`1.MapNullableValue``2(``0,System.Func{`0,``0,System.Nullable{``1}})",
            static () => PerCall(F.Some, static option => option.MapNullableValue(1, static (value, step) => (int?)(value + step))),
            static () => PerCall(F.None, static option => option.MapNullableValue(1, static (value, step) => (int?)(value + step)))),
        new("M:MonadicTypes.Option`1.Match``1(System.Func{`0,``0},System.Func{``0})",
            static () => PerCall(F.Some, static option => option.Match(static value => value, static () => 0)),
            static () => PerCall(F.None, static option => option.Match(static value => value, static () => 0))),
        new("M:MonadicTypes.Option`1.Match``2(``0,System.Func{`0,``0,``1},System.Func{``0,``1})",
            static () => PerCall(F.Some, static option => option.Match(1, static (value, step) => value + step, static step => step)),
            static () => PerCall(F.None, static option => option.Match(1, static (value, step) => value + step, static step => step))),
        new("M:MonadicTypes.Option`1.Match``3(``1,``2)",
            static () => PerCall(F.Some, static option => option.Match<int, Inc, NoneZero>(default, default)),
            static () => PerCall(F.None, static option => option.Match<int, Inc, NoneZero>(default, default))),
        new("P:MonadicTypes.Option`1.None",
            static () => PerCall(0, static _ => Option<string>.None)),
        new("M:MonadicTypes.Option`1.Some(`0)",
            static () => PerCall(42, static value => Option<int>.Some(value))),
        new("M:MonadicTypes.Option`1.Switch(System.Action{`0},System.Action)",
            static () => PerCall(F.Some, static option =>
            {
                option.Switch(static _ => { }, static () => { });
                return option;
            }),
            static () => PerCall(F.None, static option =>
            {
                option.Switch(static _ => { }, static () => { });
                return option;
            })),
        new("M:MonadicTypes.Option`1.Switch``1(``0,System.Action{`0,``0},System.Action{``0})",
            static () => PerCall(F.Some, static option =>
            {
                option.Switch(1, static (_, _) => { }, static _ => { });
                return option;
            }),
            static () => PerCall(F.None, static option =>
            {
                option.Switch(1, static (_, _) => { }, static _ => { });
                return option;
            })),
        new("M:MonadicTypes.Option`1.Tap(System.Action{`0})",
            static () => PerCall(F.Some, static option => option.Tap(static _ => { })),
            static () => PerCall(F.None, static option => option.Tap(static _ => { }))),
        new("M:MonadicTypes.Option`1.Tap``1(MonadicTypes.ValueAction{`0,``0})",
            static () => PerCall(F.Some, static option => option.Tap(new ValueAction<int, Nop>(default))),
            static () => PerCall(F.None, static option => option.Tap(new ValueAction<int, Nop>(default)))),
        new("M:MonadicTypes.Option`1.Tap``1(``0)",
            static () => PerCall(F.Some, static option => option.Tap(default(Nop))),
            static () => PerCall(F.None, static option => option.Tap(default(Nop)))),
        new("M:MonadicTypes.Option`1.Tap``1(``0,System.Action{`0,``0})",
            static () => PerCall(F.Some, static option => option.Tap(1, static (_, _) => { })),
            static () => PerCall(F.None, static option => option.Tap(1, static (_, _) => { }))),
        new("M:MonadicTypes.Option`1.TryGetValue(`0@)",
            static () => PerCall(F.Some, static option => option.TryGetValue(out int value) ? value : 0),
            static () => PerCall(F.None, static option => option.TryGetValue(out int value) ? value : 0)),
        new("P:MonadicTypes.Option`1.Value",
            static () => PerCall(F.Some, static option => option.Value),
            static () => PerCall(F.None, static option =>
            {
                try
                {
                    return option.Value;
                }
                catch (InvalidOperationException)
                {
                    return -1;
                }
            })),
        new("M:MonadicTypes.Option`1.ValueOr(`0)",
            static () => PerCall(F.Some, static option => option.ValueOr(0)),
            static () => PerCall(F.None, static option => option.ValueOr(0))),
        new("M:MonadicTypes.Option`1.ValueOrElse(System.Func{`0})",
            static () => PerCall(F.Some, static option => option.ValueOrElse(static () => 0)),
            static () => PerCall(F.None, static option => option.ValueOrElse(static () => 0))),
        new("M:MonadicTypes.Option`1.ValueOrElse``1(``0,System.Func{``0,`0})",
            static () => PerCall(F.Some, static option => option.ValueOrElse(0, static fallback => fallback)),
            static () => PerCall(F.None, static option => option.ValueOrElse(0, static fallback => fallback))),
        new("M:MonadicTypes.Option`1.Zip``1(MonadicTypes.Option{``0})",
            static () => PerCall(F.Some, static option => option.Zip(F.Some)),
            static () => PerCall(F.None, static option => option.Zip(F.Some))),
        new("M:MonadicTypes.Option`1.op_Implicit(`0)~MonadicTypes.Option{`0}",
            static () => PerCall(42, static value => (Option<int>)value)),
    ];

    private static readonly AllocationProbe[] ResultProbes =
    [
        new("M:MonadicTypes.Result.Fail``1(``0)",
            static () => PerCall(F.Err, static error => Result.Fail(error))),
        new("M:MonadicTypes.Result.Ok``1",
            static () => PerCall(0, static _ => Result.Ok<Error>())),
        new("M:MonadicTypes.Result`2.BiMap``2(System.Func{`0,``0},System.Func{`1,``1})",
            static () => PerCall(F.Ok, static result => result.BiMap(static value => value + 1L, static error => new Code(error.NumericType))),
            static () => PerCall(F.Bad, static result => result.BiMap(static value => value + 1L, static error => new Code(error.NumericType)))),
        new("M:MonadicTypes.Result`2.BiMap``3(``0,System.Func{`0,``0,``1},System.Func{`1,``0,``2})",
            static () => PerCall(F.Ok, static result => result.BiMap(1L, static (value, step) => value + step, static (error, _) => new Code(error.NumericType))),
            static () => PerCall(F.Bad, static result => result.BiMap(1L, static (value, step) => value + step, static (error, _) => new Code(error.NumericType)))),
        new("M:MonadicTypes.Result`2.Bind(System.Func{`0,MonadicTypes.Result{`0,`1}})",
            static () => PerCall(F.Ok, static result => result.Bind(static value => Result<int, Error>.Ok(value + 1))),
            static () => PerCall(F.Bad, static result => result.Bind(static value => Result<int, Error>.Ok(value + 1)))),
        new("M:MonadicTypes.Result`2.Bind``1(System.Func{`0,MonadicTypes.Result{``0,`1}})",
            static () => PerCall(F.Ok, static result => result.Bind(static value => Result<long, Error>.Ok(value + 1L))),
            static () => PerCall(F.Bad, static result => result.Bind(static value => Result<long, Error>.Ok(value + 1L)))),
        new("M:MonadicTypes.Result`2.Bind``1(``0)",
            static () => PerCall(F.Ok, static result => result.Bind(default(OkInc))),
            static () => PerCall(F.Bad, static result => result.Bind(default(OkInc)))),
        new("M:MonadicTypes.Result`2.Bind``2(MonadicTypes.ValueFunction{`0,MonadicTypes.Result{``0,`1},``1})",
            static () => PerCall(F.Ok, static result => result.Bind(new ValueFunction<int, Result<long, Error>, OkLongInc>(default))),
            static () => PerCall(F.Bad, static result => result.Bind(new ValueFunction<int, Result<long, Error>, OkLongInc>(default)))),
        new("M:MonadicTypes.Result`2.Bind``2(System.Func{`0,MonadicTypes.Result{``0,``1}},System.Func{``1,`1})",
            static () => PerCall(F.Ok, static result => result.Bind(static value => Result<long, Code>.Ok(value + 1L), static _ => F.Err)),
            static () => PerCall(F.Ok, static result => result.Bind(static value => Result<long, Code>.Fail(new Code(value)), static _ => F.Err))),
        new("M:MonadicTypes.Result`2.Bind``2(``0,System.Func{`0,``0,MonadicTypes.Result{``1,`1}})",
            static () => PerCall(F.Ok, static result => result.Bind(1, static (value, step) => Result<int, Error>.Ok(value + step))),
            static () => PerCall(F.Bad, static result => result.Bind(1, static (value, step) => Result<int, Error>.Ok(value + step)))),
        new("M:MonadicTypes.Result`2.Bind``2(``1)",
            static () => PerCall(F.Ok, static result => result.Bind<long, OkLongInc>(default(OkLongInc))),
            static () => PerCall(F.Bad, static result => result.Bind<long, OkLongInc>(default(OkLongInc)))),
        new("M:MonadicTypes.Result`2.Bind``3(``0,System.Func{`0,``0,MonadicTypes.Result{``1,``2}},System.Func{``2,`1})",
            static () => PerCall(F.Ok, static result => result.Bind(1, static (value, step) => Result<long, Code>.Ok(value + step), static _ => F.Err)),
            static () => PerCall(F.Ok, static result => result.Bind(1, static (value, step) => Result<long, Code>.Fail(new Code(value + step)), static _ => F.Err))),
        new("M:MonadicTypes.Result`2.BindError``1(System.Func{`1,MonadicTypes.Result{`0,``0}})",
            static () => PerCall(F.Ok, static result => result.BindError(static error => Result<int, Error>.Ok(error.NumericType))),
            static () => PerCall(F.Bad, static result => result.BindError(static error => Result<int, Error>.Ok(error.NumericType)))),
        new("M:MonadicTypes.Result`2.BindError``2(``0,System.Func{`1,``0,MonadicTypes.Result{`0,``1}})",
            static () => PerCall(F.Ok, static result => result.BindError(1, static (error, step) => Result<int, Error>.Ok(error.NumericType + step))),
            static () => PerCall(F.Bad, static result => result.BindError(1, static (error, step) => Result<int, Error>.Ok(error.NumericType + step)))),
        new("M:MonadicTypes.Result`2.BindError``2(``1)",
            static () => PerCall(F.Ok, static result => result.BindError<Error, RecoverZero>(default)),
            static () => PerCall(F.Bad, static result => result.BindError<Error, RecoverZero>(default))),
        new("M:MonadicTypes.Result`2.Deconstruct(System.Boolean@,`0@,`1@)",
            static () => PerCall(F.Ok, static result =>
            {
                (bool success, int value, Error? _) = result;
                return success ? value : 0;
            }),
            static () => PerCall(F.Bad, static result =>
            {
                (bool success, int value, Error? _) = result;
                return success ? value : 0;
            })),
        new("M:MonadicTypes.Result`2.Ensure(System.Func{`0,System.Boolean},System.Func{`0,`1})",
            static () => PerCall(F.Ok, static result => result.Ensure(static value => value > 0, static _ => F.Err)),
            static () => PerCall(F.Ok, static result => result.Ensure(static value => value < 0, static _ => F.Err))),
        new("M:MonadicTypes.Result`2.Ensure``1(``0,System.Func{`0,``0,System.Boolean},System.Func{`0,``0,`1})",
            static () => PerCall(F.Ok, static result => result.Ensure(0, static (value, floor) => value > floor, static (_, _) => F.Err)),
            static () => PerCall(F.Ok, static result => result.Ensure(0, static (value, floor) => value < floor, static (_, _) => F.Err))),
        new("M:MonadicTypes.Result`2.Equals(MonadicTypes.Result{`0,`1})",
            static () => PerCall(F.Ok, static result => result.Equals(F.Ok)),
            static () => PerCall(F.Bad, static result => result.Equals(F.Bad))),
        new("P:MonadicTypes.Result`2.Error",
            static () => PerCall(F.Bad, static result => result.Error),
            static () => PerCall(F.Ok, static result =>
            {
                try
                {
                    return result.Error;
                }
                catch (InvalidOperationException)
                {
                    return null;
                }
            })),
        new("M:MonadicTypes.Result`2.Fail(`1)",
            static () => PerCall(F.Err, static error => Result<int, Error>.Fail(error))),
        new("M:MonadicTypes.Result`2.Finally``1(``0,System.Action{``0})",
            static () => PerCall(F.Ok, static result => result.Finally(1, static _ => { })),
            static () => PerCall(F.Bad, static result => result.Finally(1, static _ => { }))),
        new("M:MonadicTypes.Result`2.FinallyAsync``1(``0,System.Func{``0,System.Threading.Tasks.ValueTask})",
            static () => PerCall(F.Ok, static result => F.Completed(result.FinallyAsync(1, static _ => ValueTask.CompletedTask))),
            static () => PerCall(F.Bad, static result => F.Completed(result.FinallyAsync(1, static _ => ValueTask.CompletedTask)))),
        new("M:MonadicTypes.Result`2.GetHashCode",
            static () => PerCall(F.Ok, static result => result.GetHashCode()),
            static () => PerCall(F.Bad, static result => result.GetHashCode())),
        new("P:MonadicTypes.Result`2.IsFailure",
            static () => PerCall(F.Ok, static result => result.IsFailure),
            static () => PerCall(F.Bad, static result => result.IsFailure)),
        new("P:MonadicTypes.Result`2.IsInitialized",
            static () => PerCall(F.Ok, static result => result.IsInitialized),
            static () => PerCall(F.Bad, static result => result.IsInitialized)),
        new("P:MonadicTypes.Result`2.IsSuccess",
            static () => PerCall(F.Ok, static result => result.IsSuccess),
            static () => PerCall(F.Bad, static result => result.IsSuccess)),
        new("M:MonadicTypes.Result`2.Map(System.Func{`0,`0})",
            static () => PerCall(F.Ok, static result => result.Map(static value => value + 1)),
            static () => PerCall(F.Bad, static result => result.Map(static value => value + 1))),
        new("M:MonadicTypes.Result`2.Map``1(System.Func{`0,``0})",
            static () => PerCall(F.Ok, static result => result.Map(static value => (long)value)),
            static () => PerCall(F.Bad, static result => result.Map(static value => (long)value))),
        new("M:MonadicTypes.Result`2.Map``1(``0)",
            static () => PerCall(F.Ok, static result => result.Map(default(Inc))),
            static () => PerCall(F.Bad, static result => result.Map(default(Inc)))),
        new("M:MonadicTypes.Result`2.Map``2(MonadicTypes.ValueFunction{`0,``0,``1})",
            static () => PerCall(F.Ok, static result => result.Map(new ValueFunction<int, long, IncLong>(default))),
            static () => PerCall(F.Bad, static result => result.Map(new ValueFunction<int, long, IncLong>(default)))),
        new("M:MonadicTypes.Result`2.Map``2(``0,System.Func{`0,``0,``1})",
            static () => PerCall(F.Ok, static result => result.Map(10, static (value, state) => value + state)),
            static () => PerCall(F.Bad, static result => result.Map(10, static (value, state) => value + state))),
        new("M:MonadicTypes.Result`2.Map``2(``1)",
            static () => PerCall(F.Ok, static result => result.Map<long, IncLong>(default(IncLong))),
            static () => PerCall(F.Bad, static result => result.Map<long, IncLong>(default(IncLong)))),
        new("M:MonadicTypes.Result`2.MapError``1(System.Func{`1,``0})",
            static () => PerCall(F.Ok, static result => result.MapError(static error => new Code(error.NumericType))),
            static () => PerCall(F.Bad, static result => result.MapError(static error => new Code(error.NumericType)))),
        new("M:MonadicTypes.Result`2.MapError``2(``0,System.Func{`1,``0,``1})",
            static () => PerCall(F.Ok, static result => result.MapError(1, static (error, step) => new Code(error.NumericType + step))),
            static () => PerCall(F.Bad, static result => result.MapError(1, static (error, step) => new Code(error.NumericType + step)))),
        new("M:MonadicTypes.Result`2.Match``1(System.Func{`0,``0},System.Func{`1,``0})",
            static () => PerCall(F.Ok, static result => result.Match(static value => value, static error => error.NumericType)),
            static () => PerCall(F.Bad, static result => result.Match(static value => value, static error => error.NumericType))),
        new("M:MonadicTypes.Result`2.Match``2(``0,System.Func{`0,``0,``1},System.Func{`1,``0,``1})",
            static () => PerCall(F.Ok, static result => result.Match(1, static (value, step) => value + step, static (error, step) => error.NumericType + step)),
            static () => PerCall(F.Bad, static result => result.Match(1, static (value, step) => value + step, static (error, step) => error.NumericType + step))),
        new("M:MonadicTypes.Result`2.Match``3(``1,``2)",
            static () => PerCall(F.Ok, static result => result.Match<int, Inc, ErrCode>(default, default)),
            static () => PerCall(F.Bad, static result => result.Match<int, Inc, ErrCode>(default, default))),
        new("M:MonadicTypes.Result`2.Ok(`0)",
            static () => PerCall(42, static value => Result<int, Error>.Ok(value))),
        new("M:MonadicTypes.Result`2.Recover(System.Func{`1,MonadicTypes.Result{`0,`1}})",
            static () => PerCall(F.Ok, static result => result.Recover(static _ => Result<int, Error>.Ok(0))),
            static () => PerCall(F.Bad, static result => result.Recover(static _ => Result<int, Error>.Ok(0)))),
        new("M:MonadicTypes.Result`2.Recover``1(``0,System.Func{`1,``0,MonadicTypes.Result{`0,`1}})",
            static () => PerCall(F.Ok, static result => result.Recover(0, static (_, fallback) => Result<int, Error>.Ok(fallback))),
            static () => PerCall(F.Bad, static result => result.Recover(0, static (_, fallback) => Result<int, Error>.Ok(fallback)))),
        new("M:MonadicTypes.Result`2.Switch(System.Action{`0},System.Action{`1})",
            static () => PerCall(F.Ok, static result =>
            {
                result.Switch(static _ => { }, static _ => { });
                return result;
            }),
            static () => PerCall(F.Bad, static result =>
            {
                result.Switch(static _ => { }, static _ => { });
                return result;
            })),
        new("M:MonadicTypes.Result`2.Switch``1(``0,System.Action{`0,``0},System.Action{`1,``0})",
            static () => PerCall(F.Ok, static result =>
            {
                result.Switch(1, static (_, _) => { }, static (_, _) => { });
                return result;
            }),
            static () => PerCall(F.Bad, static result =>
            {
                result.Switch(1, static (_, _) => { }, static (_, _) => { });
                return result;
            })),
        new("M:MonadicTypes.Result`2.Tap(System.Action{`0})",
            static () => PerCall(F.Ok, static result => result.Tap(static _ => { })),
            static () => PerCall(F.Bad, static result => result.Tap(static _ => { }))),
        new("M:MonadicTypes.Result`2.Tap``1(MonadicTypes.ValueAction{`0,``0})",
            static () => PerCall(F.Ok, static result => result.Tap(new ValueAction<int, Nop>(default))),
            static () => PerCall(F.Bad, static result => result.Tap(new ValueAction<int, Nop>(default)))),
        new("M:MonadicTypes.Result`2.Tap``1(``0)",
            static () => PerCall(F.Ok, static result => result.Tap(default(Nop))),
            static () => PerCall(F.Bad, static result => result.Tap(default(Nop)))),
        new("M:MonadicTypes.Result`2.Tap``1(``0,System.Action{`0,``0})",
            static () => PerCall(F.Ok, static result => result.Tap(1, static (_, _) => { })),
            static () => PerCall(F.Bad, static result => result.Tap(1, static (_, _) => { }))),
        new("M:MonadicTypes.Result`2.TapAsync(System.Func{`0,System.Threading.Tasks.ValueTask})",
            static () => PerCall(F.Ok, static result => F.Completed(result.TapAsync(static _ => ValueTask.CompletedTask))),
            static () => PerCall(F.Bad, static result => F.Completed(result.TapAsync(static _ => ValueTask.CompletedTask)))),
        new("M:MonadicTypes.Result`2.TapAsync``1(``0,System.Func{`0,``0,System.Threading.Tasks.ValueTask})",
            static () => PerCall(F.Ok, static result => F.Completed(result.TapAsync(1, static (_, _) => ValueTask.CompletedTask))),
            static () => PerCall(F.Bad, static result => F.Completed(result.TapAsync(1, static (_, _) => ValueTask.CompletedTask)))),
        new("M:MonadicTypes.Result`2.TapError(System.Action{`1})",
            static () => PerCall(F.Ok, static result => result.TapError(static _ => { })),
            static () => PerCall(F.Bad, static result => result.TapError(static _ => { }))),
        new("M:MonadicTypes.Result`2.TapError``1(MonadicTypes.ValueAction{`1,``0})",
            static () => PerCall(F.Ok, static result => result.TapError(new ValueAction<Error, NopError>(default))),
            static () => PerCall(F.Bad, static result => result.TapError(new ValueAction<Error, NopError>(default)))),
        new("M:MonadicTypes.Result`2.TapError``1(``0)",
            static () => PerCall(F.Ok, static result => result.TapError(default(NopError))),
            static () => PerCall(F.Bad, static result => result.TapError(default(NopError)))),
        new("M:MonadicTypes.Result`2.TapError``1(``0,System.Action{`1,``0})",
            static () => PerCall(F.Ok, static result => result.TapError(1, static (_, _) => { })),
            static () => PerCall(F.Bad, static result => result.TapError(1, static (_, _) => { }))),
        new("M:MonadicTypes.Result`2.ToString",
            static () => PerCall(F.Ok, static result => result.ToString()),
            static () => PerCall(F.Bad, static result => result.ToString())),
        new("M:MonadicTypes.Result`2.TryGetError(`1@)",
            static () => PerCall(F.Ok, static result => result.TryGetError(out Error? error) ? error : null),
            static () => PerCall(F.Bad, static result => result.TryGetError(out Error? error) ? error : null)),
        new("M:MonadicTypes.Result`2.TryGetValue(`0@)",
            static () => PerCall(F.Ok, static result => result.TryGetValue(out int value) ? value : 0),
            static () => PerCall(F.Bad, static result => result.TryGetValue(out int value) ? value : 0)),
        new("P:MonadicTypes.Result`2.Value",
            static () => PerCall(F.Ok, static result => result.Value),
            static () => PerCall(F.Bad, static result =>
            {
                try
                {
                    return result.Value;
                }
                catch (InvalidOperationException)
                {
                    return -1;
                }
            })),
        new("M:MonadicTypes.Result`2.ValueOr(`0)",
            static () => PerCall(F.Ok, static result => result.ValueOr(0)),
            static () => PerCall(F.Bad, static result => result.ValueOr(0))),
        new("M:MonadicTypes.Result`2.ValueOrElse(System.Func{`1,`0})",
            static () => PerCall(F.Ok, static result => result.ValueOrElse(static error => error.NumericType)),
            static () => PerCall(F.Bad, static result => result.ValueOrElse(static error => error.NumericType))),
        new("M:MonadicTypes.Result`2.ValueOrElse``1(``0,System.Func{`1,``0,`0})",
            static () => PerCall(F.Ok, static result => result.ValueOrElse(1, static (error, step) => error.NumericType + step)),
            static () => PerCall(F.Bad, static result => result.ValueOrElse(1, static (error, step) => error.NumericType + step))),
        new("M:MonadicTypes.Result`2.op_Implicit(`0)~MonadicTypes.Result{`0,`1}",
            static () => PerCall(42, static value => (Result<int, Error>)value)),
        new("M:MonadicTypes.Result`2.op_Implicit(`1)~MonadicTypes.Result{`0,`1}",
            static () => PerCall(F.Err, static error => (Result<int, Error>)error)),
    ];

    private static readonly AllocationProbe[] CompositionProbes =
    [
        new("M:MonadicTypes.ResultCompositionExtensions.Flatten``2(MonadicTypes.Result{MonadicTypes.Result{``0,``1},``1}@)",
            static () => PerCall(F.NestedOk, static result => result.Flatten()),
            static () => PerCall(F.NestedBad, static result => result.Flatten())),
        new("M:MonadicTypes.ResultCompositionExtensions.RequireSome``2(MonadicTypes.Result{MonadicTypes.Option{``0},``1}@,System.Func{``1})",
            static () => PerCall(F.OkSome, static result => result.RequireSome(static () => F.Err)),
            static () => PerCall(F.OkNone, static result => result.RequireSome(static () => F.Err))),
        new("M:MonadicTypes.ResultCompositionExtensions.RequireSome``2(MonadicTypes.Result{MonadicTypes.Option{``0},``1}@,``1)",
            static () => PerCall(F.OkSome, static result => result.RequireSome(F.Err)),
            static () => PerCall(F.OkNone, static result => result.RequireSome(F.Err))),
        new("M:MonadicTypes.ResultCompositionExtensions.RequireSome``3(MonadicTypes.Result{MonadicTypes.Option{``0},``1}@,``2,System.Func{``2,``1})",
            static () => PerCall(F.OkSome, static result => result.RequireSome(F.Err, static error => error)),
            static () => PerCall(F.OkNone, static result => result.RequireSome(F.Err, static error => error))),
        new("M:MonadicTypes.ResultCompositionExtensions.ToResult``2(MonadicTypes.Option{``0}@,System.Func{``1})",
            static () => PerCall(F.Some, static option => option.ToResult(static () => F.Err)),
            static () => PerCall(F.None, static option => option.ToResult(static () => F.Err))),
        new("M:MonadicTypes.ResultCompositionExtensions.ToResult``3(MonadicTypes.Option{``0}@,``1,System.Func{``1,``2})",
            static () => PerCall(F.Some, static option => option.ToResult(1, static _ => F.Err)),
            static () => PerCall(F.None, static option => option.ToResult(1, static _ => F.Err))),
        new("M:MonadicTypes.ResultCompositionExtensions.ToResult``2(MonadicTypes.Option{``0}@,``1)",
            static () => PerCall(F.Some, static option => option.ToResult(F.Err)),
            static () => PerCall(F.None, static option => option.ToResult(F.Err))),
        new("M:MonadicTypes.ResultCompositionExtensions.Transpose``2(MonadicTypes.Option{MonadicTypes.Result{``0,``1}}@)",
            static () => PerCall(F.SomeOk, static option => option.Transpose()),
            static () => PerCall(F.SomeBad, static option => option.Transpose())),
        new("M:MonadicTypes.ResultCompositionExtensions.Transpose``2(MonadicTypes.Result{MonadicTypes.Option{``0},``1}@)",
            static () => PerCall(F.OkSome, static result => result.Transpose()),
            static () => PerCall(F.FailedOption, static result => result.Transpose())),
        new("M:MonadicTypes.ResultCompositionExtensions.Traverse``3(MonadicTypes.Option{``0}@,System.Func{``0,MonadicTypes.Result{``1,``2}})",
            static () => PerCall(F.Some, static option => option.Traverse(static value => Result<int, Error>.Ok(value + 1))),
            static () => PerCall(F.Some, static option => option.Traverse(static _ => Result<int, Error>.Fail(F.Err)))),
        new("M:MonadicTypes.ResultCompositionExtensions.Traverse``4(MonadicTypes.Option{``0}@,MonadicTypes.ValueFunction{``0,MonadicTypes.Result{``1,``2},``3})",
            static () => PerCall(F.Some, static option => option.Traverse(new ValueFunction<int, Result<int, Error>, OkInc>(default))),
            static () => PerCall(F.Some, static option => option.Traverse(new ValueFunction<int, Result<int, Error>, FailInt>(default)))),
        new("M:MonadicTypes.ResultCompositionExtensions.Traverse``4(MonadicTypes.Option{``0}@,``1,System.Func{``0,``1,MonadicTypes.Result{``2,``3}})",
            static () => PerCall(F.Some, static option => option.Traverse(1, static (value, step) => Result<int, Error>.Ok(value + step))),
            static () => PerCall(F.Some, static option => option.Traverse(1, static (_, _) => Result<int, Error>.Fail(F.Err)))),
        new("M:MonadicTypes.ResultCompositionExtensions.Traverse``4(MonadicTypes.Option{``0}@,``3)",
            static () => PerCall(F.Some, static option => option.Traverse<int, int, Error, OkInc>(default(OkInc))),
            static () => PerCall(F.Some, static option => option.Traverse<int, int, Error, FailInt>(default(FailInt)))),
    ];
}
