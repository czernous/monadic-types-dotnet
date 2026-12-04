using System.Runtime.CompilerServices;

namespace MonadicTypes;

/// <summary>Provides composition helpers for errors with compile-time widening conversions.</summary>
/// <example>
/// <code language="csharp">
/// Result&lt;Receipt, Error&gt; receipt = order.BindWidened(static (Order placed) =&gt; Receipts.Create(placed));
/// </code>
/// </example>
public static class ResultErrorExtensions
{
    /// <summary>Composes a result whose continuation fails with a narrower, convertible error.</summary>
    /// <typeparam name="T">Success type of the receiver.</typeparam>
    /// <typeparam name="TError">Wide error type of the receiver and of the composed result.</typeparam>
    /// <param name="result">Result to compose.</param>
    extension<T, TError>(in Result<T, TError> result) where TError : notnull
    {
        /// <summary>
        /// Composes a successful result and widens the continuation's domain error without
        /// boxing or requiring a conversion on the already-wide failure branch.
        /// </summary>
        /// <typeparam name="TResult">Continuation success type.</typeparam>
        /// <typeparam name="TDomainError">Convertible domain error type.</typeparam>
        /// <param name="next">Continuation invoked only for success.</param>
        /// <returns>The continuation result widened to <typeparamref name="TError"/>.</returns>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Receipt, ApplicationError&gt; receipt = order.BindWidened(CreateReceipt);
        /// </code>
        /// </example>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult, TError> BindWidened<TResult, TDomainError>(
            Func<T, Result<TResult, TDomainError>> next)
            where TDomainError : notnull, IErrorConvertible<TError>
        {
            if (result.IsFailure)
            {
                return Result<TResult, TError>.Fail(result.Error);
            }

            Result<TResult, TDomainError> nextResult = next(result.Value);
            return nextResult.IsSuccess
                ? Result<TResult, TError>.Ok(nextResult.Value)
                : Result<TResult, TError>.Fail(nextResult.Error.ToError());
        }

        /// <summary>
        /// Composes a successful result with caller-owned state and widens the continuation's domain error
        /// without boxing or requiring a conversion on the already-wide failure branch.
        /// </summary>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TResult">Continuation success type.</typeparam>
        /// <typeparam name="TDomainError">Convertible domain error type.</typeparam>
        /// <param name="state">State passed unchanged to the continuation.</param>
        /// <param name="next">Continuation invoked only for success.</param>
        /// <returns>The continuation result widened to <typeparamref name="TError"/>.</returns>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Receipt, ApplicationError&gt; receipt = order.BindWidened(clock, static (value, c) =&gt; CreateReceipt(value, c));
        /// </code>
        /// </example>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult, TError> BindWidened<TState, TResult, TDomainError>(
            TState state,
            Func<T, TState, Result<TResult, TDomainError>> next)
            where TDomainError : notnull, IErrorConvertible<TError>
        {
            if (result.IsFailure)
            {
                return Result<TResult, TError>.Fail(result.Error);
            }

            Result<TResult, TDomainError> nextResult = next(result.Value, state);
            return nextResult.IsSuccess
                ? Result<TResult, TError>.Ok(nextResult.Value)
                : Result<TResult, TError>.Fail(nextResult.Error.ToError());
        }
    }
}
