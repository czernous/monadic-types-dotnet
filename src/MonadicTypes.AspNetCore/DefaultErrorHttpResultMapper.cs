using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MonadicTypes.AspNetCore;

/// <summary>Maps structured errors to the library's default RFC 9457 HTTP result.</summary>
/// <example>
/// <code language="csharp">
/// ProblemHttpResult response = default(DefaultErrorHttpResultMapper).Map(error, httpContext);
/// </code>
/// </example>
[SuppressMessage("Performance", "CA1815:Override equals and operator equals on value types", Justification = "A stateless mapper is invoked, never compared; equality members would add public API with no use (do not erode the developer surface).")]
public readonly struct DefaultErrorHttpResultMapper : IHttpResultMapper<Error, ProblemHttpResult>
{
    /// <summary>Maps <paramref name="failure"/> to a strongly typed problem result.</summary>
    /// <param name="failure">Error to map.</param>
    /// <param name="httpContext">Optional request context included in the problem payload.</param>
    /// <returns>The mapped problem result.</returns>
    /// <example>
    /// <code language="csharp">
    /// ProblemHttpResult response = mapper.Map(error, httpContext);
    /// </code>
    /// </example>
    public ProblemHttpResult Map(in Error failure, HttpContext? httpContext) =>
        ErrorProblemDetails.ToHttpResult(failure, httpContext);
}
