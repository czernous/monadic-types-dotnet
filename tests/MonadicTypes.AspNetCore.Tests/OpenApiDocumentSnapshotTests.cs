using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using MonadicTypes.AspNetCore.OpenApi;

namespace MonadicTypes.AspNetCore.Tests;

/// <summary>
/// Pins the whole generated document, not selected fields, so every target framework is held to
/// the output Microsoft.OpenApi 2 produced for MonadicTypes.NET 0.3.0-preview.2. The snapshot was
/// recorded from that release's source; net10.0 runs against Microsoft.OpenApi 2 and net11.0 against
/// Microsoft.OpenApi 3, and both must reproduce it.
/// </summary>
/// <remarks>
/// Three members are written by ASP.NET Core rather than by this library, and ASP.NET Core 11 writes
/// them differently: it emits OpenAPI 3.2.0 by default, its server URL has no trailing slash, and it
/// orders tags differently. Those are asserted per framework and excluded from the comparison; every
/// path, response, schema, example and error-code enumeration must still match exactly.
/// </remarks>
public sealed class OpenApiDocumentSnapshotTests
{
    private const string SnapshotFile = "OpenApiDocumentSnapshot.json";

#if NET11_0_OR_GREATER
    private const string SpecificationVersion = "3.2.0";
    private const string ServerUrl = "http://localhost";
#else
    private const string SpecificationVersion = "3.1.1";
    private const string ServerUrl = "http://localhost/";
#endif

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    [Fact]
    public async Task GeneratedDocument_MatchesTheRecordedSnapshotOnEveryTargetFramework()
    {
        JsonNode actual = await GenerateDocumentAsync();
        JsonNode expected = JsonNode.Parse(
            await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, SnapshotFile), TestContext.Current.CancellationToken))!;

        Assert.Equal(SpecificationVersion, actual["openapi"]?.GetValue<string>());
        Assert.Equal(ServerUrl, actual["servers"]?[0]?["url"]?.GetValue<string>());
        Assert.Equal(TagNames(expected), TagNames(actual));
        Assert.True(
            JsonNode.DeepEquals(WithoutFrameworkMembers(expected), WithoutFrameworkMembers(actual)),
            $"The generated OpenAPI document differs from {SnapshotFile}:{Environment.NewLine}{actual.ToJsonString(Indented)}");
    }

    private static string[] TagNames(JsonNode document)
    {
        JsonArray tags = document["tags"]!.AsArray();
        string[] names = new string[tags.Count];
        for (int index = 0; index < names.Length; index++)
        {
            names[index] = tags[index]!["name"]!.GetValue<string>();
        }

        Array.Sort(names, StringComparer.Ordinal);
        return names;
    }

    private static JsonObject WithoutFrameworkMembers(JsonNode document)
    {
        JsonObject copy = document.DeepClone().AsObject();
        _ = copy.Remove("openapi");
        _ = copy.Remove("servers");
        _ = copy.Remove("tags");
        return copy;
    }

    private static async Task<JsonNode> GenerateDocumentAsync()
    {
        // ASP.NET Core tags minimal-API endpoints with the application name, which defaults to the entry
        // assembly and so to whichever runner hosts the tests. Naming this assembly keeps the snapshot about
        // this library's output rather than the runner; MVC also loads application parts by this name, so it
        // must be an assembly that exists.
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(OpenApiDocumentSnapshotTests).Assembly.GetName().Name,
        });
        _ = builder.WebHost.UseTestServer();
        _ = builder.Services.AddErrorCatalogOpenApi();
        _ = builder.Services.AddControllers().AddApplicationPart(typeof(OpenApiCompatibilityController).Assembly);
        await using WebApplication app = builder.Build();
        _ = app.MapOpenApi();
        _ = app.MapGet("/catalog/{id:int}", static (int id) => TypedResults.Ok(id))
            .ProducesErrorCatalog(
                new(ErrorType.NotFound, "ITEM_NOT_FOUND", "The item was not found."),
                new(ErrorType.Conflict, "ITEM_CONFLICT", "The item conflicts with existing state."),
                new(ErrorType.Validation, "ITEM_INVALID", "The item is invalid."));
        _ = app.MapGet("/explicit", static () => ErrorProblemDetails.ToHttpResult(
                Error.Conflict("STALE", "Reload the resource."), 412))
            .ProducesErrorCatalog(
                new(ErrorType.Conflict, "STALE", "Reload the resource.", 412),
                new(ErrorType.Conflict, "PRECONDITION_REQUIRED", "Supply If-Match.", 428));
        _ = app.MapGet("/custom", static () => TypedResults.Ok(1))
            .ProducesErrorCatalog(new ErrorCatalogEntry(ErrorType.Custom, "CUSTOM_FAILURE", "A custom failure."));
        _ = app.MapGet("/attributes", static () => TypedResults.Ok(1))
            .WithMetadata(
                new ProducesErrorCatalogAttribute(ErrorType.Unauthorized, "SIGN_IN", "Sign in first."),
                new ProducesErrorCatalogAttribute(ErrorType.Forbidden, "NOT_ALLOWED", "Not allowed."));
        _ = app.MapGet("/uncatalogued", static () => TypedResults.Ok(1))
            .ProducesErrors(ErrorType.NotFound);
        _ = app.MapControllers();
        await app.StartAsync(TestContext.Current.CancellationToken);

        using HttpClient client = app.GetTestClient();
        string document = await client.GetStringAsync(new Uri("/openapi/v1.json", UriKind.Relative), TestContext.Current.CancellationToken);
        return JsonNode.Parse(document)!;
    }
}
