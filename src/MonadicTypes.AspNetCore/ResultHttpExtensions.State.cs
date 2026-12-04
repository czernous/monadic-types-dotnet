using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MonadicTypes.AspNetCore;

/// <summary>
/// The caller-state overloads: each mapper receives the caller's state as its last argument, so it can stay
/// <see langword="static"/> instead of capturing a closure
/// (<c language="text">docs/adr/0004-delegate-taking-operations-offer-caller-state-overloads.md</c>).
/// </summary>
public static partial class ResultHttpExtensions
{
    extension<T>(in Result<T, Error> result)
    {
        /// <summary>
        /// Maps success with a delegate that takes caller-owned state, and structured failure with the default
        /// problem policy.
        /// </summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Created&lt;User&gt;, ProblemHttpResult&gt; response = result.ToHttpResult(links, static (user, l) =&gt; TypedResults.Created(l.For(user), user), httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <param name="state">State passed unchanged to <paramref name="success"/>.</param>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="httpContext">Optional request context included in the problem payload.</param>
        /// <returns>The mapped success or the problem result.</returns>
        public Results<TSuccess, ProblemHttpResult> ToHttpResult<
            TState,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess>(
            TState state,
            Func<T, TState, TSuccess> success,
            HttpContext? httpContext = null)
            where TSuccess : IResult => result.IsSuccess
                ? success(result.Value, state)
                : ErrorProblemDetails.ToHttpResult(result.Error, httpContext);
    }

    extension<T>(in Result<T, ValidationErrors> result)
    {
        /// <summary>
        /// Maps success with a delegate that takes caller-owned state, and failures to a validation problem result.
        /// </summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Created&lt;Order&gt;, ValidationProblem&gt; response = result.ToHttpResult(links, static (order, l) =&gt; TypedResults.Created(l.For(order), order), httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <param name="state">State passed unchanged to <paramref name="success"/>.</param>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="httpContext">Optional request context included in the problem payload.</param>
        /// <returns>The mapped success or the validation problem result.</returns>
        public Results<TSuccess, ValidationProblem> ToHttpResult<
            TState,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess>(
            TState state,
            Func<T, TState, TSuccess> success,
            HttpContext? httpContext = null)
            where TSuccess : IResult => result.IsSuccess
                ? success(result.Value, state)
                : ValidationErrorProblemDetails.ToHttpResult(result.Error, httpContext);
    }

    extension<T, TError>(in Result<T, TError> result)
        where TError : notnull, IErrorConvertible<Error>
    {
        /// <summary>
        /// Maps success with a delegate that takes caller-owned state, and converts a domain error to the default
        /// problem result.
        /// </summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Created&lt;Order&gt;, ProblemHttpResult&gt; response = result.ToHttpResult(links, static (order, l) =&gt; TypedResults.Created(l.For(order), order), httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <param name="state">State passed unchanged to <paramref name="success"/>.</param>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="httpContext">Optional request context included in the problem payload.</param>
        /// <returns>The mapped success or the problem result.</returns>
        public Results<TSuccess, ProblemHttpResult> ToHttpResult<
            TState,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess>(
            TState state,
            Func<T, TState, TSuccess> success,
            HttpContext? httpContext = null)
            where TSuccess : IResult => result.IsSuccess
                ? success(result.Value, state)
                : ErrorProblemDetails.ToHttpResult(result.Error.ToError(), httpContext);
    }

    extension<T, TError>(in Result<T, TError> result) where TError : notnull
    {
        /// <summary>
        /// Fully caller-owned mapping path for any error type, with caller-owned state passed to both mappers.
        /// </summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Ok&lt;Order&gt;, Conflict&lt;string&gt;&gt; response = result.ToHttpResult(culture, static (order, c) =&gt; TypedResults.Ok(order), static (error, c) =&gt; TypedResults.Conflict(error.Describe(c)));
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <typeparam name="TFailure">HTTP result type produced for failure.</typeparam>
        /// <param name="state">State passed unchanged to the active mapper.</param>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="failure">Maps the error; invoked only for failure.</param>
        /// <returns>The mapped success or failure result.</returns>
        public Results<TSuccess, TFailure> ToHttpResult<
            TState,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TFailure>(
            TState state,
            Func<T, TState, TSuccess> success,
            Func<TError, TState, TFailure> failure)
            where TSuccess : IResult
            where TFailure : IResult => result.IsSuccess
                ? success(result.Value, state)
                : failure(result.Error, state);

        /// <summary>
        /// Maps failure with a value-type mapper while retaining a delegate success mapper that takes caller-owned
        /// state.
        /// </summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Created&lt;Order&gt;, ProblemHttpResult&gt; response = result.ToHttpResult(links, static (order, l) =&gt; TypedResults.Created(l.For(order), order), new OrderProblemMapper(), httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TState">Caller state type.</typeparam>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <typeparam name="TFailure">HTTP result type produced for failure.</typeparam>
        /// <typeparam name="TMapper">Value-type mapper that maps the error to <typeparamref name="TFailure"/>.</typeparam>
        /// <param name="state">State passed unchanged to <paramref name="success"/>.</param>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="failure">Value-type mapper invoked only for failure.</param>
        /// <param name="httpContext">Optional request context passed to <paramref name="failure"/>.</param>
        /// <returns>The mapped success or failure result.</returns>
        public Results<TSuccess, TFailure> ToHttpResult<
            TState,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TFailure,
            TMapper>(
            TState state,
            Func<T, TState, TSuccess> success,
            TMapper failure,
            HttpContext? httpContext = null)
            where TSuccess : IResult
            where TFailure : IResult
            where TMapper : struct, IHttpResultMapper<TError, TFailure> => result.IsSuccess
                ? success(result.Value, state)
                : failure.Map(result.Error, httpContext);
    }
}
