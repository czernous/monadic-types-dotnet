using Microsoft.AspNetCore.Http;

namespace MonadicTypes.AspNetCore;

/// <summary>Maps any Result error at the HTTP boundary without DI or reflection.</summary>
/// <typeparam name="TError">Failure type the mapper accepts.</typeparam>
/// <typeparam name="TResult">HTTP result type the mapper produces.</typeparam>
/// <example>
/// <code language="csharp">
/// readonly struct NotFoundMapper : IHttpResultMapper&lt;Error, NotFound&gt; { public NotFound Map(in Error failure, HttpContext? httpContext) =&gt; TypedResults.NotFound(); }
/// </code>
/// </example>
public interface IHttpResultMapper<TError, out TResult>
    where TError : notnull
    where TResult : IResult
{
    /// <summary>Maps an error to a strongly typed HTTP result.</summary>
    /// <example>
    /// <code language="csharp">
    /// ProblemHttpResult result = mapper.Map(error, httpContext);
    /// </code>
    /// </example>
    /// <param name="failure">The failure value to map.</param>
    /// <param name="httpContext">Optional request context for transport-specific metadata.</param>
    /// <returns>The mapped HTTP result.</returns>
    TResult Map(in TError failure, HttpContext? httpContext);
}
