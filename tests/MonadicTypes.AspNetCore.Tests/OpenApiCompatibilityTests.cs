using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using MonadicTypes.AspNetCore.OpenApi;

namespace MonadicTypes.AspNetCore.Tests;

public sealed class OpenApiCompatibilityTests
{
    [Fact]
    public async Task ExplicitStatuses_KeepRuntimeAndCatalogExamplesAligned()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        _ = builder.WebHost.UseTestServer();
        _ = builder.Services.AddErrorCatalogOpenApi();
        _ = builder.Services.AddControllers().AddApplicationPart(typeof(OpenApiCompatibilityController).Assembly);
        await using WebApplication app = builder.Build();
        _ = app.MapOpenApi();
        _ = app.MapGet("/explicit", static () => ErrorProblemDetails.ToHttpResult(
                Error.Conflict("STALE", "Reload the resource."), 412))
            .ProducesErrorCatalog(
                new(ErrorType.Conflict, "STALE", "Reload the resource.", 412),
                new(ErrorType.Conflict, "PRECONDITION_REQUIRED", "Supply If-Match.", 428));
        _ = app.MapControllers();
        await app.StartAsync(TestContext.Current.CancellationToken);

        using HttpClient client = app.GetTestClient();
        using HttpResponseMessage response = await client.GetAsync(new Uri("/explicit", UriKind.Relative), TestContext.Current.CancellationToken);
        using JsonDocument runtime = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        using JsonDocument document = JsonDocument.Parse(await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken));

        Assert.Equal(412, (int)response.StatusCode);
        Assert.Equal("urn:problem-type:http-412", runtime.RootElement.GetProperty("type").GetString());
        Assert.Equal("Precondition Failed", runtime.RootElement.GetProperty("title").GetString());
        AssertCatalog(document.RootElement, "/explicit", "412", "STALE", "Reload the resource.");
        AssertCatalog(document.RootElement, "/explicit", "428", "PRECONDITION_REQUIRED", "Supply If-Match.");
        AssertCatalog(document.RootElement, "/compatibility/controller/explicit", "422", "INVALID_CONTENT", "Invalid content.");
        JsonElement responses = document.RootElement.GetProperty("paths").GetProperty("/explicit")
            .GetProperty("get").GetProperty("responses");
        Assert.False(responses.TryGetProperty("409", out _));
        JsonElement example = responses.GetProperty("412").GetProperty("content")
            .GetProperty("application/problem+json").GetProperty("examples").GetProperty("STALE").GetProperty("value");
        Assert.Equal(runtime.RootElement.GetProperty("type").GetString(), example.GetProperty("type").GetString());
        Assert.Equal(runtime.RootElement.GetProperty("title").GetString(), example.GetProperty("title").GetString());
    }

    [Fact]
    public async Task GeneratedDocumentIncludesMinimalAndControllerProblemResponses()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        _ = builder.WebHost.UseTestServer();
        _ = builder.Services.AddErrorCatalogOpenApi();
        _ = builder.Services
            .AddControllers()
            .AddApplicationPart(typeof(OpenApiCompatibilityController).Assembly);

        await using WebApplication app = builder.Build();
        Assert.Null(app.Services.GetService<IProblemDetailsService>());
        _ = app.MapOpenApi();
        _ = app.MapGet("/minimal/{id:int}", (int id) => TypedResults.Ok(id))
            .ProducesErrorCatalog(
                new(ErrorType.NotFound, "ITEM_NOT_FOUND", "The item was not found."),
                new(ErrorType.Conflict, "ITEM_CONFLICT", "The item conflicts with existing state."));
        _ = app.MapControllers();
        await app.StartAsync(TestContext.Current.CancellationToken);

        using HttpClient client = app.GetTestClient();
        string document = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken);
        using JsonDocument json = JsonDocument.Parse(document);

        AssertProblemResponse(json.RootElement, "/minimal/{id}", "404");
        AssertProblemResponse(json.RootElement, "/minimal/{id}", "409");
        AssertProblemResponse(json.RootElement, "/compatibility/controller", "404");
        AssertCatalog(
            json.RootElement,
            "/minimal/{id}",
            "404",
            "ITEM_NOT_FOUND",
            "The item was not found.");
        AssertCatalog(
            json.RootElement,
            "/minimal/{id}",
            "409",
            "ITEM_CONFLICT",
            "The item conflicts with existing state.");
        AssertCatalog(
            json.RootElement,
            "/compatibility/controller",
            "404",
            "CONTROLLER_NOT_FOUND",
            "The controller resource was not found.");
    }

    [Fact]
    public async Task GeneratedDocumentRejectsDuplicateCodesAcrossStatuses()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        _ = builder.WebHost.UseTestServer();
        _ = builder.Services.AddErrorCatalogOpenApi();

        await using WebApplication app = builder.Build();
        _ = app.MapOpenApi();
        _ = app.MapGet("/duplicate", static () => TypedResults.Ok(1))
            .WithMetadata(
                new ProducesErrorCatalogAttribute(
                    ErrorType.NotFound,
                    "DUPLICATE",
                    "Not found."),
                new ProducesErrorCatalogAttribute(
                    ErrorType.Conflict,
                    "DUPLICATE",
                    "Conflict."));
        await app.StartAsync(TestContext.Current.CancellationToken);

        using HttpClient client = app.GetTestClient();
        InvalidOperationException exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken));

        Assert.Contains("duplicate code 'DUPLICATE'", exception.Message, StringComparison.Ordinal);
    }

    private static void AssertProblemResponse(JsonElement document, string path, string statusCode)
    {
        JsonElement response = document
            .GetProperty("paths")
            .GetProperty(path)
            .GetProperty("get")
            .GetProperty("responses")
            .GetProperty(statusCode);

        Assert.True(response.GetProperty("content").TryGetProperty("application/problem+json", out _));
    }

    private static void AssertCatalog(
        JsonElement document,
        string path,
        string statusCode,
        string code,
        string description)
    {
        JsonElement mediaType = document
            .GetProperty("paths")
            .GetProperty(path)
            .GetProperty("get")
            .GetProperty("responses")
            .GetProperty(statusCode)
            .GetProperty("content")
            .GetProperty("application/problem+json");
        JsonElement codes = mediaType
            .GetProperty("schema")
            .GetProperty("allOf")[1]
            .GetProperty("properties")
            .GetProperty("code")
            .GetProperty("enum");
        JsonElement example = mediaType.GetProperty("examples").GetProperty(code);

        using JsonElement.ArrayEnumerator values = codes.EnumerateArray();
        Assert.Contains(values, value => string.Equals(
            value.GetString(),
            code,
            StringComparison.Ordinal));
        Assert.Equal(description, example.GetProperty("summary").GetString());
        Assert.Equal(code, example.GetProperty("value").GetProperty("code").GetString());
        Assert.Equal(int.Parse(statusCode, System.Globalization.CultureInfo.InvariantCulture),
            example.GetProperty("value").GetProperty("status").GetInt32());
        Assert.False(example.GetProperty("value").TryGetProperty("traceId", out _));
    }
}

[ApiController]
[Route("compatibility/controller")]
[SuppressMessage("Maintainability", "CA1515:Consider making public types internal", Justification = "MVC discovers only public controllers, and the test needs this one in the generated document.")]
public sealed class OpenApiCompatibilityController : ControllerBase
{
    [HttpGet("explicit")]
    [ProducesError(ErrorType.Validation, 422)]
    [ProducesErrorCatalog(ErrorType.Validation, "INVALID_CONTENT", "Invalid content.", 422)]
    public ActionResult<int> Explicit() => Ok(1);

    [HttpGet]
    [ProducesError(ErrorType.NotFound)]
    [ProducesErrorCatalog(
        ErrorType.NotFound,
        "CONTROLLER_NOT_FOUND",
        "The controller resource was not found.")]
    public ActionResult<int> Get() => Ok(1);
}
