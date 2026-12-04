using System.Runtime.CompilerServices;

namespace MonadicTypes;

/// <summary>Provides composition between nested <see cref="Result{T, E}"/> and <see cref="Option{T}"/> values.</summary>
/// <example>
/// <code language="csharp">
/// Result&lt;User, LookupError&gt; user = repository.Find(id).RequireSome(LookupError.NotFound);
/// </code>
/// </example>
public static class ResultCompositionExtensions
{
    /// <summary>Composition for a result whose success is itself a result.</summary>
    /// <typeparam name="T">Inner success type.</typeparam>
    /// <typeparam name="TError">Failure type shared by both layers.</typeparam>
    /// <param name="result">Nested result to compose.</param>
    extension<T, TError>(in Result<Result<T, TError>, TError> result) where TError : notnull
    {
        /// <summary>Removes one result layer while preserving the first failure encountered.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LookupError&gt; flat = nestedResult.Flatten();
        /// </code>
        /// </example>
        /// <returns>The nested success result or the outer failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> Flatten() => result.IsSuccess
            ? result.Value
            : Result<T, TError>.Fail(result.Error);
    }

    /// <summary>Composition for a fallible lookup that may find nothing.</summary>
    /// <typeparam name="T">Contained value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <param name="result">Result holding an optional value.</param>
    extension<T, TError>(in Result<Option<T>, TError> result) where TError : notnull
    {
        /// <summary>Requires a successful option to contain a value using an eagerly supplied error.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LookupError&gt; required = result.RequireSome(LookupError.NotFound);
        /// </code>
        /// </example>
        /// <param name="whenNone">Failure used only for a successful absent option.</param>
        /// <returns>The contained value, the original failure, or the supplied absence failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> RequireSome(TError whenNone)
        {
            if (result.IsFailure)
            {
                return Result<T, TError>.Fail(result.Error);
            }

            Option<T> option = result.Value;
            return option.HasValue
                ? Result<T, TError>.Ok(option.Value)
                : Result<T, TError>.Fail(whenNone);
        }

        /// <summary>Requires a successful option to contain a value using a caller-state error factory.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LookupError&gt; required = result.RequireSome(id, static key =&gt; LookupError.NotFound(key));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <param name="state">State passed unchanged to the error factory.</param>
        /// <param name="whenNone">Factory invoked only for a successful absent option.</param>
        /// <returns>The contained value, the original failure, or the generated absence failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> RequireSome<TState>(TState state, Func<TState, TError> whenNone)
        {
            if (result.IsFailure)
            {
                return Result<T, TError>.Fail(result.Error);
            }

            Option<T> option = result.Value;
            return option.HasValue
                ? Result<T, TError>.Ok(option.Value)
                : Result<T, TError>.Fail(whenNone(state));
        }

        /// <summary>Requires a successful option to contain a value.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LookupError&gt; required = result.RequireSome(static () =&gt; LookupError.NotFound);
        /// </code>
        /// </example>
        /// <param name="whenNone">Error factory invoked only for a successful absent option.</param>
        /// <returns>The contained value, the original failure, or the generated absence failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> RequireSome(Func<TError> whenNone)
        {
            if (result.IsFailure)
            {
                return Result<T, TError>.Fail(result.Error);
            }

            Option<T> option = result.Value;
            return option.HasValue
                ? Result<T, TError>.Ok(option.Value)
                : Result<T, TError>.Fail(whenNone());
        }

        /// <summary>Exchanges the result and option layers without losing a failure.</summary>
        /// <example>
        /// <code language="csharp">
        /// Option&lt;Result&lt;User, LookupError&gt;&gt; transposed = result.Transpose();
        /// </code>
        /// </example>
        /// <returns>
        /// None for a successful absent value, Some containing success for a present value,
        /// or Some containing the original failure.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Option<Result<T, TError>> Transpose()
        {
            if (result.IsFailure)
            {
                return Option<Result<T, TError>>.Some(Result<T, TError>.Fail(result.Error));
            }

            Option<T> option = result.Value;
            return option.HasValue
                ? Option<Result<T, TError>>.Some(Result<T, TError>.Ok(option.Value))
                : Option<Result<T, TError>>.None;
        }
    }

    /// <summary>Composition for an optional value whose presence carries a result.</summary>
    /// <typeparam name="T">Success type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <param name="option">Option holding a result.</param>
    extension<T, TError>(in Option<Result<T, TError>> option) where TError : notnull
    {
        /// <summary>Exchanges the option and result layers while treating absence as a successful absence.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Option&lt;User&gt;, LookupError&gt; transposed = option.Transpose();
        /// </code>
        /// </example>
        /// <returns>The contained result with its success wrapped in an option, or a successful None.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<Option<T>, TError> Transpose()
        {
            if (option.IsNone)
            {
                return Result<Option<T>, TError>.Ok(Option<T>.None);
            }

            Result<T, TError> result = option.Value;
            return result.IsSuccess
                ? Result<Option<T>, TError>.Ok(Option<T>.Some(result.Value))
                : Result<Option<T>, TError>.Fail(result.Error);
        }
    }

    /// <summary>Traversal of an optional value through a fallible selector.</summary>
    /// <typeparam name="TSource">Contained value type.</typeparam>
    /// <param name="option">Option to traverse.</param>
    extension<TSource>(in Option<TSource> option)
    {
        /// <summary>Traverses Some through a generated callable wrapper and preserves None.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Option&lt;Address&gt;, LookupError&gt; address = option.Traverse(Projections.Functions.ToDomain);
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <typeparam name="TFunction">Wrapped value-function type.</typeparam>
        /// <param name="selector">Selector invoked only for Some.</param>
        /// <returns>A failed selector result, Some containing its success, or successful None.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<Option<TResult>, TError> Traverse<TResult, TError, TFunction>(
            ValueFunction<TSource, Result<TResult, TError>, TFunction> selector)
            where TError : notnull
            where TFunction : struct, IValueFunction<TSource, Result<TResult, TError>> =>
            ResultCompositionExtensions.Traverse<TSource, TResult, TError,
                ValueFunction<TSource, Result<TResult, TError>, TFunction>>(option, selector);

        /// <summary>Traverses a present value through a fallible selector and preserves absence.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Option&lt;Address&gt;, LookupError&gt; address = option.Traverse(LoadAddress);
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <param name="selector">Selector invoked only for Some.</param>
        /// <returns>A failed selector result, Some containing its success, or successful None.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<Option<TResult>, TError> Traverse<TResult, TError>(
            Func<TSource, Result<TResult, TError>> selector)
            where TError : notnull
        {
            if (option.IsNone)
            {
                return Result<Option<TResult>, TError>.Ok(Option<TResult>.None);
            }

            Result<TResult, TError> selected = selector(option.Value);
            return selected.IsSuccess
                ? Result<Option<TResult>, TError>.Ok(Option<TResult>.Some(selected.Value))
                : Result<Option<TResult>, TError>.Fail(selected.Error);
        }

        /// <summary>Traverses Some with caller-owned state and preserves None.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Option&lt;Address&gt;, LookupError&gt; address = option.Traverse(country, static (line, code) =&gt; Address.Create(line, code));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <param name="state">State passed unchanged to the selector.</param>
        /// <param name="selector">Selector invoked only for Some.</param>
        /// <returns>A failed selector result, Some containing its success, or successful None.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<Option<TResult>, TError> Traverse<TState, TResult, TError>(
            TState state,
            Func<TSource, TState, Result<TResult, TError>> selector)
            where TError : notnull
        {
            if (option.IsNone)
            {
                return Result<Option<TResult>, TError>.Ok(Option<TResult>.None);
            }

            Result<TResult, TError> selected = selector(option.Value, state);
            return selected.IsSuccess
                ? Result<Option<TResult>, TError>.Ok(Option<TResult>.Some(selected.Value))
                : Result<Option<TResult>, TError>.Fail(selected.Error);
        }

        /// <summary>Traverses Some through an allocation-free callable and preserves None.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Option&lt;Address&gt;, LookupError&gt; address = option.Traverse&lt;Address, LookupError, ParseAddress&gt;(new ParseAddress());
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <typeparam name="TFunction">Value-function type.</typeparam>
        /// <param name="selector">Selector invoked only for Some.</param>
        /// <returns>A failed selector result, Some containing its success, or successful None.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<Option<TResult>, TError> Traverse<TResult, TError, TFunction>(TFunction selector)
            where TError : notnull
            where TFunction : struct, IValueFunction<TSource, Result<TResult, TError>>
        {
            if (option.IsNone)
            {
                return Result<Option<TResult>, TError>.Ok(Option<TResult>.None);
            }

            Result<TResult, TError> selected = selector.Invoke(option.Value);
            return selected.IsSuccess
                ? Result<Option<TResult>, TError>.Ok(Option<TResult>.Some(selected.Value))
                : Result<Option<TResult>, TError>.Fail(selected.Error);
        }
    }

    /// <summary>Conversion of an option into a result.</summary>
    /// <typeparam name="T">Contained value type.</typeparam>
    /// <param name="option">Option to convert.</param>
    extension<T>(in Option<T> option)
    {
        /// <summary>Converts an option to a result using an eagerly supplied absence error.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LookupError&gt; required = option.ToResult(LookupError.NotFound);
        /// </code>
        /// </example>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <param name="whenNone">Failure returned for None.</param>
        /// <returns>Success containing the present value or the supplied failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> ToResult<TError>(TError whenNone) where TError : notnull =>
            option.HasValue ? Result<T, TError>.Ok(option.Value) : Result<T, TError>.Fail(whenNone);

        /// <summary>Converts an option to a result using a lazy absence error factory.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LookupError&gt; required = option.ToResult(static () =&gt; LookupError.NotFound);
        /// </code>
        /// </example>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <param name="whenNone">Factory invoked only for None.</param>
        /// <returns>Success containing the present value or the generated failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> ToResult<TError>(Func<TError> whenNone) where TError : notnull =>
            option.HasValue ? Result<T, TError>.Ok(option.Value) : Result<T, TError>.Fail(whenNone());

        /// <summary>Converts an option to a result using a lazy absence error factory with caller-owned state.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User, LookupError&gt; required = option.ToResult(userId, static id =&gt; LookupError.NotFound(id));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <param name="state">State passed unchanged to the factory.</param>
        /// <param name="whenNone">Factory invoked only for None.</param>
        /// <returns>Success containing the present value or the generated failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T, TError> ToResult<TState, TError>(TState state, Func<TState, TError> whenNone)
            where TError : notnull =>
            option.HasValue ? Result<T, TError>.Ok(option.Value) : Result<T, TError>.Fail(whenNone(state));
    }
}
