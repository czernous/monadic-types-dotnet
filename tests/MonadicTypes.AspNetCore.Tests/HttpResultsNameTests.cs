using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace MonadicTypes.AspNetCore.Tests;

/// <summary>
/// The union case types live in <c language="csharp">MonadicTypes.Cases</c>, which a consumer imports only to match on
/// cases, because a root-namespace <c language="csharp">Ok&lt;T&gt;</c> makes ASP.NET Core's <c language="csharp">Ok&lt;TValue&gt;</c>
/// ambiguous (CS0104) in every file that imports both - and <c language="csharp">Results&lt;Ok&lt;T&gt;, ...&gt;</c> is the
/// standard minimal-API return type (docs/adr/0016-union-cases-are-opt-in.md). This file imports the root namespace
/// beside <c language="csharp">HttpResults</c> and names <c language="csharp">Ok&lt;T&gt;</c>, so the suite stops compiling
/// the moment the root namespace gains a colliding name.
/// </summary>
public sealed class HttpResultsNameTests
{
    [Fact]
    public void ARootImportLeavesTheHttpResultNamesUnambiguous()
    {
        Results<Ok<int>, NotFound> response = Result<int, string>.Ok(7).ToHttpResult(
            static value => TypedResults.Ok(value),
            static _ => TypedResults.NotFound());

        Assert.Equal(7, Assert.IsType<Ok<int>>(response.Result).Value);
    }
}
