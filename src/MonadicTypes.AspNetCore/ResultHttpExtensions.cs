using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MonadicTypes.AspNetCore;

/// <summary>Maps result branches to strongly typed ASP.NET Core HTTP results.</summary>
/// <example>
/// <code language="csharp">
/// app.MapGet("/users/{id}", static async (Guid id, IUserStore users, HttpContext httpContext) =&gt; (await users.FindAsync(id)).ToHttpResult(TypedResults.Ok, httpContext));
/// </code>
/// </example>
public static partial class ResultHttpExtensions
{
    /// <summary>Maps a result to a typed HTTP response.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <param name="result">Result to map.</param>
    extension<T>(in Result<T, Error> result)
    {
        /// <summary>Maps success with a delegate and structured failure with the default problem policy.</summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Ok&lt;User&gt;, ProblemHttpResult&gt; response = result.ToHttpResult(TypedResults.Ok, httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="httpContext">Optional request context included in the problem payload.</param>
        /// <returns>The success mapping for a success, or the failure response for a failure.</returns>
        public Results<TSuccess, ProblemHttpResult> ToHttpResult<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess>(
            Func<T, TSuccess> success,
            HttpContext? httpContext = null)
            where TSuccess : IResult => result.IsSuccess
                ? success(result.Value)
                : ErrorProblemDetails.ToHttpResult(result.Error, httpContext);

        /// <summary>Maps success with a value-function struct and structured failure with the default problem policy.</summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Ok&lt;User&gt;, ProblemHttpResult&gt; response = result.ToHttpResult&lt;User, Ok&lt;User&gt;, UserResponses&gt;(default(UserResponses), httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <typeparam name="TSuccessMapper">Allocation-free callable that maps the success value to <typeparamref name="TSuccess"/>.</typeparam>
        /// <param name="success">Allocation-free callable invoked only for success.</param>
        /// <param name="httpContext">Optional request context included in the problem payload.</param>
        /// <returns>The success mapping for a success, or the failure response for a failure.</returns>
        public Results<TSuccess, ProblemHttpResult> ToHttpResult<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess,
            TSuccessMapper>(
            TSuccessMapper success,
            HttpContext? httpContext = null)
            where TSuccess : IResult
            where TSuccessMapper : struct, IValueFunction<T, TSuccess> => result.IsSuccess
                ? success.Invoke(result.Value)
                : ErrorProblemDetails.ToHttpResult(result.Error, httpContext);

    }

    /// <summary>Maps a result to a typed HTTP response.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <param name="result">Result to map.</param>
    extension<T>(in Result<T, ValidationErrors> result)
    {
        /// <summary>Maps success with a delegate and failures to a validation problem result.</summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Created&lt;Order&gt;, ValidationProblem&gt; response = validated.ToHttpResult(static order =&gt; TypedResults.Created($"/orders/{order.Id}", order), httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="httpContext">Optional request context included in the problem payload.</param>
        /// <returns>The success mapping for a success, or the failure response for a failure.</returns>
        public Results<TSuccess, ValidationProblem> ToHttpResult<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess>(
            Func<T, TSuccess> success,
            HttpContext? httpContext = null)
            where TSuccess : IResult => result.IsSuccess
                ? success(result.Value)
                : ValidationErrorProblemDetails.ToHttpResult(result.Error, httpContext);

        /// <summary>Maps success with a value-function struct and failures to a validation problem result.</summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Ok&lt;Order&gt;, ValidationProblem&gt; response = validated.ToHttpResult&lt;Order, Ok&lt;Order&gt;, OrderResponses&gt;(default(OrderResponses), httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <typeparam name="TSuccessMapper">Allocation-free callable that maps the success value to <typeparamref name="TSuccess"/>.</typeparam>
        /// <param name="success">Allocation-free callable invoked only for success.</param>
        /// <param name="httpContext">Optional request context included in the problem payload.</param>
        /// <returns>The success mapping for a success, or the failure response for a failure.</returns>
        public Results<TSuccess, ValidationProblem> ToHttpResult<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess,
            TSuccessMapper>(
            TSuccessMapper success,
            HttpContext? httpContext = null)
            where TSuccess : IResult
            where TSuccessMapper : struct, IValueFunction<T, TSuccess> => result.IsSuccess
                ? success.Invoke(result.Value)
                : ValidationErrorProblemDetails.ToHttpResult(result.Error, httpContext);
    }

    /// <summary>Maps a result to a typed HTTP response.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <typeparam name="TError">Domain error type that converts to an <see cref="Error"/>.</typeparam>
    /// <param name="result">Result to map.</param>
    extension<T, TError>(in Result<T, TError> result)
        where TError : notnull, IErrorConvertible<Error>
    {
        /// <summary>Maps success with a delegate and converts a domain error to the default problem result.</summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Ok&lt;Invoice&gt;, ProblemHttpResult&gt; response = invoiceResult.ToHttpResult(TypedResults.Ok, httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="httpContext">Optional request context included in the problem payload.</param>
        /// <returns>The success mapping for a success, or the failure response for a failure.</returns>
        public Results<TSuccess, ProblemHttpResult> ToHttpResult<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess>(
            Func<T, TSuccess> success,
            HttpContext? httpContext = null)
            where TSuccess : IResult => result.IsSuccess
                ? success(result.Value)
                : ErrorProblemDetails.ToHttpResult(result.Error.ToError(), httpContext);
    }

    /// <summary>Maps a result to a typed HTTP response.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <typeparam name="TError">Error type.</typeparam>
    /// <param name="result">Result to map.</param>
    extension<T, TError>(in Result<T, TError> result) where TError : notnull
    {
        /// <summary>
        /// Fully caller-owned mapping path for any error type. Use this to return
        /// custom ProblemDetails, framework results, or application-specific results.
        /// </summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Ok&lt;User&gt;, NotFound&lt;string&gt;&gt; response = result.ToHttpResult(TypedResults.Ok, static error =&gt; TypedResults.NotFound(error.Code));
        /// </code>
        /// </example>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <typeparam name="TFailure">HTTP result type produced for failure.</typeparam>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="failure">Maps the error; invoked only for failure.</param>
        /// <returns>The success mapping for a success, or the failure response for a failure.</returns>
        public Results<TSuccess, TFailure> ToHttpResult<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TFailure>(
            Func<T, TSuccess> success,
            Func<TError, TFailure> failure)
            where TSuccess : IResult
            where TFailure : IResult => result.IsSuccess
                ? success(result.Value)
                : failure(result.Error);

        /// <summary>Maps failure with a value-type mapper while retaining a delegate success mapper.</summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Ok&lt;User&gt;, NotFound&gt; response = result.ToHttpResult&lt;User, Error, Ok&lt;User&gt;, NotFound, NotFoundMapper&gt;(TypedResults.Ok, default(NotFoundMapper), httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <typeparam name="TFailure">HTTP result type produced for failure.</typeparam>
        /// <typeparam name="TMapper">Value-type mapper that maps the error to <typeparamref name="TFailure"/>.</typeparam>
        /// <param name="success">Maps the success value; invoked only for success.</param>
        /// <param name="failure">Value-type mapper invoked only for failure.</param>
        /// <param name="httpContext">Optional request context passed to <paramref name="failure"/>.</param>
        /// <returns>The success mapping for a success, or the failure response for a failure.</returns>
        public Results<TSuccess, TFailure> ToHttpResult<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TFailure,
            TMapper>(
            Func<T, TSuccess> success,
            TMapper failure,
            HttpContext? httpContext = null)
            where TSuccess : IResult
            where TFailure : IResult
            where TMapper : struct, IHttpResultMapper<TError, TFailure> => result.IsSuccess
                ? success(result.Value)
                : failure.Map(result.Error, httpContext);

        /// <summary>Maps both branches through value-type mappers for allocation-free dispatch.</summary>
        /// <example>
        /// <code language="csharp">
        /// Results&lt;Ok&lt;User&gt;, NotFound&gt; response = result.ToHttpResult&lt;User, Error, Ok&lt;User&gt;, NotFound, UserResponses, NotFoundMapper&gt;(default(UserResponses), default(NotFoundMapper), httpContext);
        /// </code>
        /// </example>
        /// <typeparam name="TSuccess">HTTP result type produced for success.</typeparam>
        /// <typeparam name="TFailure">HTTP result type produced for failure.</typeparam>
        /// <typeparam name="TSuccessMapper">Allocation-free callable that maps the success value to <typeparamref name="TSuccess"/>.</typeparam>
        /// <typeparam name="TFailureMapper">Value-type mapper that maps the error to <typeparamref name="TFailure"/>.</typeparam>
        /// <param name="success">Allocation-free callable invoked only for success.</param>
        /// <param name="failure">Value-type mapper invoked only for failure.</param>
        /// <param name="httpContext">Optional request context passed to <paramref name="failure"/>.</param>
        /// <returns>The success mapping for a success, or the failure response for a failure.</returns>
        public Results<TSuccess, TFailure> ToHttpResult<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TSuccess,
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods |
                                        DynamicallyAccessedMemberTypes.NonPublicMethods)] TFailure,
            TSuccessMapper,
            TFailureMapper>(
            TSuccessMapper success,
            TFailureMapper failure,
            HttpContext? httpContext = null)
            where TSuccess : IResult
            where TFailure : IResult
            where TSuccessMapper : struct, IValueFunction<T, TSuccess>
            where TFailureMapper : struct, IHttpResultMapper<TError, TFailure> => result.IsSuccess
                ? success.Invoke(result.Value)
                : failure.Map(result.Error, httpContext);
    }
}
