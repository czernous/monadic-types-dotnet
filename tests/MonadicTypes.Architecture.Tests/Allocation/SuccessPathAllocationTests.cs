using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using MonadicTypes.Async;
using MonadicTypes.Effects;
using MonadicTypes.Linq;

namespace MonadicTypes.Architecture.Tests.Allocation;

/// <summary>
/// The success and composition paths that <c language="text">benchmarks/baseline.md</c> accepts at 0 B, each held to it by a
/// test. A path added to the baseline at 0 B gets a test here in the same change.
/// </summary>
public sealed class SuccessPathAllocationTests
{
    private static readonly Result<int, TestError> Success = Result<int, TestError>.Ok(42);
    private static readonly Result<int, TestError> Failure = Result<int, TestError>.Fail(new TestError(7));
    private static readonly Result<Unit, TestError> UnitSuccess = Result.Ok<TestError>();
    private static readonly Option<int> Present = Option<int>.Some(42);
    private static readonly Func<int> Effect42 = static () => 42;
    private static readonly Func<Exception, TestError> MapException = static exception => new TestError(exception.HResult);

    [Fact]
    public void Construction_DoesNotAllocate()
    {
        Assert.Equal(0, Allocations.Measure(42, static value => Result<int, TestError>.Ok(value)));
        Assert.Equal(0, Allocations.Measure(7, static code => Result<int, TestError>.Fail(new TestError(code))));
        Assert.Equal(0, Allocations.Measure(42, static value => Option<int>.Some(value)));
    }

    [Fact]
    public void Map_OnSuccessAndFailure_DoesNotAllocate()
    {
        Assert.Equal(0, Allocations.Measure(Success, static result => result.Map(static value => value + 1)));
        Assert.Equal(0, Allocations.Measure(Success, static result => result.Map(static value => (long)value)));
        Assert.Equal(0, Allocations.Measure(Failure, static result => result.Map(static value => value + 1)));
    }

    [Fact]
    public void Map_WithCallerState_DoesNotAllocate() =>
        Assert.Equal(0, Allocations.Measure(Success, static result => result.Map(10, static (value, state) => value + state)));

    [Fact]
    public void Bind_Match_AndBindError_DoNotAllocate()
    {
        Assert.Equal(0, Allocations.Measure(
            Success,
            static result => result.Bind(static value => Result<int, TestError>.Ok(value + 1))));
        Assert.Equal(0, Allocations.Measure(
            Success,
            static result => result.Match(static value => value, static error => error.Code)));
        Assert.Equal(0, Allocations.Measure(
            Success,
            static result => result.BindError(static error => Result<int, TestError>.Ok(error.Code))));
    }

    [Fact]
    public void StructCallableMap_DoesNotAllocate()
    {
        Assert.Equal(0, Allocations.Measure(Success, static result => result.Map(default(IncrementCallable))));
        Assert.Equal(0, Allocations.Measure(Present, static option => option.Map<int, IncrementCallable>(default(IncrementCallable))));
    }

    [Fact]
    public void OptionMap_AndNoneEquality_DoNotAllocate()
    {
        Assert.Equal(0, Allocations.Measure(Present, static option => option.Map(static value => value + 1)));
        Assert.Equal(0, Allocations.Measure(Option<string>.None, static option => option == Option<string>.None));
    }

    [Fact]
    public void Combination_AndTranspose_DoNotAllocate()
    {
        Assert.Equal(0, Allocations.Measure(UnitSuccess, static unit => ResultCombination.Combine(unit, unit)));
        Assert.Equal(0, Allocations.Measure(
            Success,
            static result => ResultCombination.Map(result, result, static (first, second) => first + second)));
        Assert.Equal(0, Allocations.Measure(
            Result<Option<int>, TestError>.Ok(Present),
            static result => result.Transpose()));
    }

    [Fact]
    public void CompletedAsyncComposition_DoesNotAllocate()
    {
        Assert.Equal(0, Allocations.Measure(
            Success,
            static result => Completed(new ValueTask<Result<int, TestError>>(result).Map(static value => value + 1L))));
        Assert.Equal(0, Allocations.Measure(
            Success,
            static result => Completed(result.MapAsync(static value => ValueTask.FromResult(value + 1L)))));
    }

    [Fact]
    public void EffectSuccess_DoesNotAllocate() =>
        Assert.Equal(0, Allocations.Measure(0, static _ => Effect.Try(Effect42, MapException)));

    [Fact]
    public void LinqSelectAndSelectMany_DoNotAllocate()
    {
        Assert.Equal(0, Allocations.Measure(Success, static result => result.Select(static value => value + 1L)));
        Assert.Equal(0, Allocations.Measure(
            Success,
            static result =>
                from first in result
                from second in Increment(first)
                select first + second));
    }

    /// <summary>
    /// A completed ValueTask is the 0 B case; one that is still pending would hide a Task or state machine
    /// allocation behind a blocking read, so it fails here instead of being read.
    /// </summary>
    /// <typeparam name="T">Result type of the task.</typeparam>
    /// <param name="task">Task that must already have completed successfully.</param>
    /// <returns>The task's result.</returns>
    /// <exception cref="InvalidOperationException"><paramref name="task"/> has not completed successfully.</exception>
    [SuppressMessage("Bug", "S5034:ValueTask should be consumed correctly", Justification = "The result is read only after IsCompletedSuccessfully; a pending task fails the test instead of being read, which is what this helper asserts.")]
    private static T Completed<T>(ValueTask<T> task) =>
        task.IsCompletedSuccessfully
            ? task.GetAwaiter().GetResult()
            : throw new InvalidOperationException("The asynchronous operation did not complete synchronously.");

    private static Result<int, TestError> Increment(int value) => Result<int, TestError>.Ok(value + 1);

    private readonly record struct TestError(int Code);

    private readonly struct IncrementCallable : IValueFunction<int, int>
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Invoke(int value) => value + 1;
    }
}
