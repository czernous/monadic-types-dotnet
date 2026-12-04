using System.Runtime.CompilerServices;

namespace MonadicTypes.Collections;

/// <summary>Provides fail-fast traversal for count-known collections.</summary>
/// <example>
/// <code language="csharp">
/// Result&lt;User[], LoadError&gt; users = ids.TraverseToArray(LoadUser);
/// </code>
/// </example>
public static class ResultCollectionExtensions
{
    /// <summary>Traverses a count-known list.</summary>
    /// <typeparam name="TSource">Source item type.</typeparam>
    /// <param name="source">Items to traverse.</param>
    extension<TSource>(IReadOnlyList<TSource> source)
    {
        /// <summary>Traverses each item through a generated callable wrapper with inferred result types.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Order[], LoadError&gt; orders = rows.TraverseToArray(OrderProjections.Functions.ToOrder);
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
        /// <param name="selector">Allocation-free callable invoked once per item, in order, until the first failure.</param>
        /// <remarks>Preserves fail-fast order. Empty input reuses an empty array; non-empty input allocates one output array.</remarks>
        /// <exception cref="ArgumentNullException">The source list is null.</exception>
        /// <returns>A success holding every selected value in source order, or the first failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult[], TError> TraverseToArray<TResult, TError, TFunction>(
            ValueFunction<TSource, Result<TResult, TError>, TFunction> selector)
            where TError : notnull
            where TFunction : struct, IValueFunction<TSource, Result<TResult, TError>> =>
            ResultCollectionExtensions.TraverseToArray<TSource, TResult, TError,
                ValueFunction<TSource, Result<TResult, TError>, TFunction>>(source, selector);

        /// <summary>Traverses each item once and returns a newly allocated array of successful values.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User[], LoadError&gt; users = ids.TraverseToArray(LoadUser);
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <param name="selector">Selector invoked once per item, in order, until the first failure.</param>
        /// <remarks>Empty input reuses <see cref="Array.Empty{T}"/>. Non-empty input allocates exactly one output array, including when a later item fails.</remarks>
        /// <exception cref="ArgumentNullException">The source list or <paramref name="selector"/> is null.</exception>
        /// <returns>A success holding every selected value in source order, or the first failure.</returns>
        public Result<TResult[], TError> TraverseToArray<TResult, TError>(
            Func<TSource, Result<TResult, TError>> selector)
            where TError : notnull
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);

            int count = source.Count;
            if (count is 0)
            {
                return Result<TResult[], TError>.Ok([]);
            }

            TResult[] output = new TResult[count];
            for (int index = 0; index < count; index++)
            {
                Result<TResult, TError> selected = selector(source[index]);
                if (selected.IsFailure)
                {
                    return Result<TResult[], TError>.Fail(selected.Error);
                }

                output[index] = selected.Value;
            }

            return Result<TResult[], TError>.Ok(output);
        }

        /// <summary>Traverses each item once using caller-owned state and returns a new array.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Order[], LoadError&gt; orders = ids.TraverseToArray(repository, static (id, store) =&gt; store.Load(id));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <param name="state">State passed unchanged to <paramref name="selector"/>.</param>
        /// <param name="selector">Selector invoked once per item, in order, until the first failure.</param>
        /// <exception cref="ArgumentNullException">The source list or <paramref name="selector"/> is null.</exception>
        /// <returns>A success holding every selected value in source order, or the first failure.</returns>
        public Result<TResult[], TError> TraverseToArray<TState, TResult, TError>(
            TState state,
            Func<TSource, TState, Result<TResult, TError>> selector)
            where TError : notnull
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(selector);

            int count = source.Count;
            if (count is 0)
            {
                return Result<TResult[], TError>.Ok([]);
            }

            TResult[] output = new TResult[count];
            for (int index = 0; index < count; index++)
            {
                Result<TResult, TError> selected = selector(source[index], state);
                if (selected.IsFailure)
                {
                    return Result<TResult[], TError>.Fail(selected.Error);
                }

                output[index] = selected.Value;
            }

            return Result<TResult[], TError>.Ok(output);
        }

        /// <summary>Traverses each item once using an allocation-free callable and returns a new array.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User[], LoadError&gt; users = ids.TraverseToArray&lt;Guid, User, LoadError, LoadUser&gt;(default(LoadUser));
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
        /// <param name="selector">Allocation-free callable invoked once per item, in order, until the first failure.</param>
        /// <exception cref="ArgumentNullException">The source list is null.</exception>
        /// <returns>A success holding every selected value in source order, or the first failure.</returns>
        public Result<TResult[], TError> TraverseToArray<TResult, TError, TFunction>(TFunction selector)
            where TError : notnull
            where TFunction : struct, IValueFunction<TSource, Result<TResult, TError>>
        {
            ArgumentNullException.ThrowIfNull(source);

            int count = source.Count;
            if (count is 0)
            {
                return Result<TResult[], TError>.Ok([]);
            }

            TResult[] output = new TResult[count];
            for (int index = 0; index < count; index++)
            {
                Result<TResult, TError> selected = selector.Invoke(source[index]);
                if (selected.IsFailure)
                {
                    return Result<TResult[], TError>.Fail(selected.Error);
                }

                output[index] = selected.Value;
            }

            return Result<TResult[], TError>.Ok(output);
        }
    }

    /// <summary>Traverses a contiguous span.</summary>
    /// <typeparam name="TSource">Source item type.</typeparam>
    /// <param name="source">Items to traverse.</param>
    extension<TSource>(ReadOnlySpan<TSource> source)
    {
        /// <summary>Traverses each span item through a generated callable wrapper with inferred result types.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Order[], LoadError&gt; orders = rows.AsSpan().TraverseToArray(OrderProjections.Functions.ToOrder);
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
        /// <param name="selector">Allocation-free callable invoked once per item, in order, until the first failure.</param>
        /// <remarks>Preserves fail-fast order. Empty input reuses an empty array; non-empty input allocates one output array.</remarks>
        /// <returns>A success holding every selected value in source order, or the first failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult[], TError> TraverseToArray<TResult, TError, TFunction>(
            ValueFunction<TSource, Result<TResult, TError>, TFunction> selector)
            where TError : notnull
            where TFunction : struct, IValueFunction<TSource, Result<TResult, TError>> =>
            ResultCollectionExtensions.TraverseToArray<TSource, TResult, TError,
                ValueFunction<TSource, Result<TResult, TError>, TFunction>>(source, selector);

        /// <summary>Traverses each span item once and returns a newly allocated array of successful values.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User[], LoadError&gt; users = ids.AsSpan().TraverseToArray(LoadUser);
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <param name="selector">Selector invoked once per item, in order, until the first failure.</param>
        /// <remarks>Empty input reuses <see cref="Array.Empty{T}"/>. Non-empty input allocates exactly one output array, including when a later item fails.</remarks>
        /// <exception cref="ArgumentNullException"><paramref name="selector"/> is null.</exception>
        /// <returns>A success holding every selected value in source order, or the first failure.</returns>
        public Result<TResult[], TError> TraverseToArray<TResult, TError>(
            Func<TSource, Result<TResult, TError>> selector)
            where TError : notnull
        {
            ArgumentNullException.ThrowIfNull(selector);
            if (source.IsEmpty)
            {
                return Result<TResult[], TError>.Ok([]);
            }

            TResult[] output = new TResult[source.Length];
            for (int index = 0; index < source.Length; index++)
            {
                Result<TResult, TError> selected = selector(source[index]);
                if (selected.IsFailure)
                {
                    return Result<TResult[], TError>.Fail(selected.Error);
                }

                output[index] = selected.Value;
            }

            return Result<TResult[], TError>.Ok(output);
        }

        /// <summary>Traverses each span item once using caller-owned state and returns a new array.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Order[], LoadError&gt; orders = ids.AsSpan().TraverseToArray(repository, static (id, store) =&gt; store.Load(id));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <param name="state">State passed unchanged to <paramref name="selector"/>.</param>
        /// <param name="selector">Selector invoked once per item, in order, until the first failure.</param>
        /// <exception cref="ArgumentNullException"><paramref name="selector"/> is null.</exception>
        /// <returns>A success holding every selected value in source order, or the first failure.</returns>
        public Result<TResult[], TError> TraverseToArray<TState, TResult, TError>(
            TState state,
            Func<TSource, TState, Result<TResult, TError>> selector)
            where TError : notnull
        {
            ArgumentNullException.ThrowIfNull(selector);
            if (source.IsEmpty)
            {
                return Result<TResult[], TError>.Ok([]);
            }

            TResult[] output = new TResult[source.Length];
            for (int index = 0; index < source.Length; index++)
            {
                Result<TResult, TError> selected = selector(source[index], state);
                if (selected.IsFailure)
                {
                    return Result<TResult[], TError>.Fail(selected.Error);
                }

                output[index] = selected.Value;
            }

            return Result<TResult[], TError>.Ok(output);
        }

        /// <summary>Traverses each span item once using an allocation-free callable and returns a new array.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User[], LoadError&gt; users = ids.AsSpan().TraverseToArray&lt;Guid, User, LoadError, LoadUser&gt;(default(LoadUser));
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Selected success type.</typeparam>
        /// <typeparam name="TError">Failure type.</typeparam>
        /// <typeparam name="TFunction">Generated callable adapter type.</typeparam>
        /// <param name="selector">Allocation-free callable invoked once per item, in order, until the first failure.</param>
        /// <returns>A success holding every selected value in source order, or the first failure.</returns>
        public Result<TResult[], TError> TraverseToArray<TResult, TError, TFunction>(TFunction selector)
            where TError : notnull
            where TFunction : struct, IValueFunction<TSource, Result<TResult, TError>>
        {
            if (source.IsEmpty)
            {
                return Result<TResult[], TError>.Ok([]);
            }

            TResult[] output = new TResult[source.Length];
            for (int index = 0; index < source.Length; index++)
            {
                Result<TResult, TError> selected = selector.Invoke(source[index]);
                if (selected.IsFailure)
                {
                    return Result<TResult[], TError>.Fail(selected.Error);
                }

                output[index] = selected.Value;
            }

            return Result<TResult[], TError>.Ok(output);
        }
    }

    /// <summary>Sequences a span of results.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <typeparam name="TError">Failure type.</typeparam>
    /// <param name="source">Results to sequence.</param>
    extension<T, TError>(ReadOnlySpan<Result<T, TError>> source) where TError : notnull
    {
        /// <summary>Converts a span of results to one newly allocated array using fail-fast semantics.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;User[], LoadError&gt; users = results.AsSpan().SequenceToArray();
        /// </code>
        /// </example>
        /// <remarks>Empty input reuses <see cref="Array.Empty{T}"/>. Non-empty input allocates one array.</remarks>
        /// <returns>A success holding every value in source order, or the first failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<T[], TError> SequenceToArray()
        {
            if (source.IsEmpty)
            {
                return Result<T[], TError>.Ok([]);
            }

            T[] output = new T[source.Length];
            for (int index = 0; index < source.Length; index++)
            {
                ref readonly Result<T, TError> item = ref source[index];
                if (item.IsFailure)
                {
                    return Result<T[], TError>.Fail(item.Error);
                }

                output[index] = item.Value;
            }

            return Result<T[], TError>.Ok(output);
        }
    }
}
