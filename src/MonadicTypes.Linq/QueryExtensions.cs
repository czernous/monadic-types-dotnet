using System.Runtime.CompilerServices;

namespace MonadicTypes.Linq;

/// <summary>Provides opt-in C# query-expression operators for results and options.</summary>
/// <example>
/// <code language="csharp">
/// Result&lt;int, LoadError&gt; id = from user in result select user.Id;
/// </code>
/// </example>
public static class QueryExtensions
{
    /// <summary>Query-expression operators over a result.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <typeparam name="TError">Error type.</typeparam>
    /// <param name="source">Result the query reads from.</param>
    extension<T, TError>(in Result<T, TError> source) where TError : notnull
    {
        /// <summary>Projects a successful result; this is query syntax's map operation.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;int, LoadError&gt; id = from user in result select user.Id;
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Mapped success type.</typeparam>
        /// <param name="selector">Projection invoked only for success.</param>
        /// <returns>The projected success, or the original failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult, TError> Select<TResult>(Func<T, TResult> selector) => source.Map(selector);

        /// <summary>Binds and projects successful results for multi-from query expressions.</summary>
        /// <example>
        /// <code language="csharp">
        /// Result&lt;Invoice, LoadError&gt; invoice = from user in userResult from account in LoadAccount(user) select new Invoice(user, account);
        /// </code>
        /// </example>
        /// <typeparam name="TIntermediate">Success type produced by <paramref name="bind"/>.</typeparam>
        /// <typeparam name="TResult">Projected success type.</typeparam>
        /// <param name="bind">Continuation invoked only for success.</param>
        /// <param name="project">Projection of the source and intermediate values, invoked only when both succeed.</param>
        /// <returns>The projected success, or the first failure.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Result<TResult, TError> SelectMany<TIntermediate, TResult>(
            Func<T, Result<TIntermediate, TError>> bind,
            Func<T, TIntermediate, TResult> project)
        {
            if (source.IsFailure)
            {
                return Result<TResult, TError>.Fail(source.Error);
            }

            T value = source.Value;
            Result<TIntermediate, TError> intermediate = bind(value);
            return intermediate.IsSuccess
                ? Result<TResult, TError>.Ok(project(value, intermediate.Value))
                : Result<TResult, TError>.Fail(intermediate.Error);
        }
    }

    /// <summary>Query-expression operators over an option.</summary>
    /// <typeparam name="T">Value type.</typeparam>
    /// <param name="source">Option the query reads from.</param>
    extension<T>(in Option<T> source)
    {
        /// <summary>Projects a present option; this is query syntax's map operation.</summary>
        /// <example>
        /// <code language="csharp">
        /// Option&lt;string&gt; email = from user in option select user.Email;
        /// </code>
        /// </example>
        /// <typeparam name="TResult">Mapped value type.</typeparam>
        /// <param name="selector">Projection invoked only for <c language="csharp">Some</c>.</param>
        /// <returns>The projected value, or <c language="csharp">None</c> when the source is absent.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Option<TResult> Select<TResult>(Func<T, TResult> selector) => source.Map(selector);

        /// <summary>Binds and projects present options for multi-from query expressions.</summary>
        /// <example>
        /// <code language="csharp">
        /// Option&lt;Receipt&gt; receipt = from order in FindOrder(id) from payment in FindPayment(order) select new Receipt(order, payment);
        /// </code>
        /// </example>
        /// <typeparam name="TIntermediate">Value type produced by <paramref name="bind"/>.</typeparam>
        /// <typeparam name="TResult">Projected value type.</typeparam>
        /// <param name="bind">Continuation invoked only for <c language="csharp">Some</c>.</param>
        /// <param name="project">Projection of the source and intermediate values, invoked only when both are present.</param>
        /// <returns>The projected value, or <c language="csharp">None</c> when either option is absent.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Option<TResult> SelectMany<TIntermediate, TResult>(
            Func<T, Option<TIntermediate>> bind,
            Func<T, TIntermediate, TResult> project)
        {
            if (source.IsNone)
            {
                return Option<TResult>.None;
            }

            T value = source.Value;
            Option<TIntermediate> intermediate = bind(value);
            return intermediate.HasValue
                ? Option<TResult>.Some(project(value, intermediate.Value))
                : Option<TResult>.None;
        }

        /// <summary>Keeps a present option only when its predicate succeeds.</summary>
        /// <example>
        /// <code language="csharp">
        /// Option&lt;User&gt; active = from user in option where user.IsActive select user;
        /// </code>
        /// </example>
        /// <param name="predicate">Predicate invoked only for a present value.</param>
        /// <returns>The source when present and accepted; otherwise <c language="csharp">None</c>.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Option<T> Where(Func<T, bool> predicate) => source.Filter(predicate);
    }
}
