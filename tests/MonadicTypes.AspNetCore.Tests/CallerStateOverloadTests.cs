using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MonadicTypes.AspNetCore.Tests;

/// <summary>
/// Each <c language="csharp">ToHttpResult</c> caller-state overload passes the caller's state to the mapper for
/// the active case and keeps the failure policy of its delegate form.
/// </summary>
public sealed class CallerStateOverloadTests
{
    private const string Location = "/orders/";

    [Fact]
    public void ErrorResult_PassesStateToTheSuccessMapper()
    {
        Results<Created<int>, ProblemHttpResult> created = Result<int, Error>.Ok(7)
            .ToHttpResult(Location, static (id, prefix) => TypedResults.Created(prefix + id.ToString(System.Globalization.CultureInfo.InvariantCulture), id));
        Results<Created<int>, ProblemHttpResult> failed = Result<int, Error>.Fail(Error.NotFound("ORDER_MISSING", "Missing."))
            .ToHttpResult(Location, static (id, prefix) => TypedResults.Created(prefix + id.ToString(System.Globalization.CultureInfo.InvariantCulture), id));

        Assert.Equal("/orders/7", Assert.IsType<Created<int>>(created.Result).Location);
        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsType<ProblemHttpResult>(failed.Result).StatusCode);
    }

    [Fact]
    public void ValidationResult_PassesStateToTheSuccessMapper()
    {
        Results<Created<int>, ValidationProblem> created = Result<int, ValidationErrors>.Ok(7)
            .ToHttpResult(Location, static (id, prefix) => TypedResults.Created(prefix + id.ToString(System.Globalization.CultureInfo.InvariantCulture), id));

        Assert.Equal("/orders/7", Assert.IsType<Created<int>>(created.Result).Location);
    }

    [Fact]
    public void ConvertibleResult_PassesStateToTheSuccessMapper()
    {
        Results<Created<int>, ProblemHttpResult> failed = Result<int, Convertible>.Fail(new Convertible("ORDER_MISSING"))
            .ToHttpResult(Location, static (id, prefix) => TypedResults.Created(prefix + id.ToString(System.Globalization.CultureInfo.InvariantCulture), id));
        Results<Created<int>, ProblemHttpResult> created = Result<int, Convertible>.Ok(7)
            .ToHttpResult(Location, static (id, prefix) => TypedResults.Created(prefix + id.ToString(System.Globalization.CultureInfo.InvariantCulture), id));

        Assert.Equal("/orders/7", Assert.IsType<Created<int>>(created.Result).Location);
        Assert.Equal(StatusCodes.Status404NotFound, Assert.IsType<ProblemHttpResult>(failed.Result).StatusCode);
    }

    [Fact]
    public void CallerOwnedResult_PassesStateToTheActiveMapper()
    {
        Results<Ok<int>, Conflict<string>> ok = Result<int, string>.Ok(7)
            .ToHttpResult(10, static (id, offset) => TypedResults.Ok(id + offset), static (error, offset) => TypedResults.Conflict(error + offset.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Results<Ok<int>, Conflict<string>> conflict = Result<int, string>.Fail("stale")
            .ToHttpResult(10, static (id, offset) => TypedResults.Ok(id + offset), static (error, offset) => TypedResults.Conflict(error + offset.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Results<Ok<int>, NotFound> mapped = Result<int, string>.Ok(7)
            .ToHttpResult<int, string, int, Ok<int>, NotFound, NotFoundMapper>(10, static (id, offset) => TypedResults.Ok(id + offset), default);

        Assert.Equal(17, Assert.IsType<Ok<int>>(ok.Result).Value);
        Assert.Equal("stale10", Assert.IsType<Conflict<string>>(conflict.Result).Value);
        Assert.Equal(17, Assert.IsType<Ok<int>>(mapped.Result).Value);
    }

    private readonly record struct Convertible(string Code) : IErrorConvertible<Error>
    {
        public Error ToError() => Error.NotFound(Code, "Order was not found.");
    }

    private readonly struct NotFoundMapper : IHttpResultMapper<string, NotFound>
    {
        public NotFound Map(in string failure, HttpContext? httpContext) => TypedResults.NotFound();
    }
}
