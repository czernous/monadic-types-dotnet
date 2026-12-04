using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using MonadicTypes.AspNetCore;
using MonadicTypes.AspNetCore.OpenApi;
using static MonadicTypes.Architecture.Tests.Allocation.Allocations;

namespace MonadicTypes.Architecture.Tests.Allocation;

internal static partial class AllocationProbes
{
    /// <summary>
    /// A success mapper returns the prebuilt F.OkResult, so a success figure is what the operation adds around
    /// the caller's result. Rendering an Error or ValidationErrors builds the problem response the caller asked
    /// for; that is the operation's one path, measured as its success.
    /// </summary>
    private static readonly AllocationProbe[] AspNetCoreProbes =
    [
        new("M:MonadicTypes.AspNetCore.DefaultErrorHttpResultMapper.Map(MonadicTypes.Error@,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Err, static error => default(DefaultErrorHttpResultMapper).Map(error, F.Http))),
        new("M:MonadicTypes.AspNetCore.ErrorCatalogEntry.#ctor(MonadicTypes.ErrorType,System.String,System.String)",
            static () => PerCall(0, static _ => new ErrorCatalogEntry(ErrorType.NotFound, "MISSING", "The value does not exist."))),
        new("M:MonadicTypes.AspNetCore.ErrorCatalogEntry.#ctor(MonadicTypes.ErrorType,System.String,System.String,System.Int32)",
            static () => PerCall(0, static _ => new ErrorCatalogEntry(ErrorType.NotFound, "MISSING", "The value does not exist.", 404))),
        new("P:MonadicTypes.AspNetCore.ErrorCatalogEntry.Code",
            static () => PerCall(F.Catalog[1], static entry => entry.Code)),
        new("P:MonadicTypes.AspNetCore.ErrorCatalogEntry.Description",
            static () => PerCall(F.Catalog[1], static entry => entry.Description)),
        new("P:MonadicTypes.AspNetCore.ErrorCatalogEntry.StatusCode",
            static () => PerCall(F.Catalog[1], static entry => entry.StatusCode)),
        new("P:MonadicTypes.AspNetCore.ErrorCatalogEntry.Type",
            static () => PerCall(F.Catalog[1], static entry => entry.Type)),
        new("M:MonadicTypes.AspNetCore.ErrorCatalogMetadata.#ctor(System.ReadOnlySpan{MonadicTypes.AspNetCore.ErrorCatalogEntry})",
            static () => PerCall(F.Catalog, static entries => new ErrorCatalogMetadata(entries))),
        new("M:MonadicTypes.AspNetCore.ErrorCatalogEntry.ToError",
            static () => PerCall(F.Catalog[1], static entry => entry.ToError())),
        new("M:MonadicTypes.AspNetCore.ErrorCatalogEntryExtensions.ToCatalogEntry(MonadicTypes.Error)",
            static () => PerCall(Error.NotFound("MISSING", "The value does not exist."), static error => error.ToCatalogEntry())),
        new("M:MonadicTypes.AspNetCore.ErrorCatalogEntryExtensions.ToCatalogEntry(MonadicTypes.Error,System.String)",
            static () => PerCall(F.Err, static error => error.ToCatalogEntry("The value is invalid."))),
        new("M:MonadicTypes.AspNetCore.ErrorCatalogMetadata.Merge(System.ReadOnlySpan{MonadicTypes.AspNetCore.ErrorCatalogMetadata})",
            static () => PerCall(F.CatalogMetadata, static catalog => ErrorCatalogMetadata.Merge(catalog, catalog))),
        new("M:MonadicTypes.AspNetCore.ErrorCatalogMetadata.AsSpan",
            static () => PerCall(F.CatalogMetadata, static catalog => catalog.AsSpan().Length)),
        new("P:MonadicTypes.AspNetCore.ErrorCatalogMetadata.Count",
            static () => PerCall(F.CatalogMetadata, static catalog => catalog.Count)),

        // Endpoint conventions run once per endpoint at startup. The builder discards what it is given, so
        // each call is measured on its own rather than on a growing metadata list.
        new("M:MonadicTypes.AspNetCore.ErrorEndpointConventionExtensions.ProducesErrorCatalog``1(``0,System.ReadOnlySpan{MonadicTypes.AspNetCore.ErrorCatalogEntry})",
            static () => PerCall(new DiscardingBuilder(), static builder => builder.ProducesErrorCatalog(F.Catalog))),
        new("M:MonadicTypes.AspNetCore.ErrorEndpointConventionExtensions.ProducesErrors``1(``0,System.ReadOnlySpan{MonadicTypes.ErrorType})",
            static () => PerCall(new DiscardingBuilder(), static builder => builder.ProducesErrors(F.Categories))),

        new("M:MonadicTypes.AspNetCore.ErrorProblemDetails.Create(MonadicTypes.Error@,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Err, static error => ErrorProblemDetails.Create(error, F.Http))),
        new("M:MonadicTypes.AspNetCore.ErrorProblemDetails.Create(MonadicTypes.Error@,System.Int32,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Err, static error => ErrorProblemDetails.Create(error, 409, F.Http))),
        new("M:MonadicTypes.AspNetCore.ErrorProblemDetails.CreateExample(MonadicTypes.Error@)",
            static () => PerCall(F.Err, static error => ErrorProblemDetails.CreateExample(error))),
        new("M:MonadicTypes.AspNetCore.ErrorProblemDetails.CreateExample(MonadicTypes.Error@,System.Int32)",
            static () => PerCall(F.Err, static error => ErrorProblemDetails.CreateExample(error, 409))),
        new("M:MonadicTypes.AspNetCore.ErrorProblemDetails.GetStatusCode(MonadicTypes.Error@)",
            static () => PerCall(F.Err, static error => ErrorProblemDetails.GetStatusCode(error))),
        new("M:MonadicTypes.AspNetCore.ErrorProblemDetails.GetStatusCode(MonadicTypes.ErrorType)",
            static () => PerCall(ErrorType.NotFound, static type => ErrorProblemDetails.GetStatusCode(type))),
        new("M:MonadicTypes.AspNetCore.ErrorProblemDetails.ToHttpResult(MonadicTypes.Error@,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Err, static error => ErrorProblemDetails.ToHttpResult(error, F.Http))),
        new("M:MonadicTypes.AspNetCore.ErrorProblemDetails.ToHttpResult(MonadicTypes.Error@,System.Int32,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Err, static error => ErrorProblemDetails.ToHttpResult(error, 409, F.Http))),
        new("M:MonadicTypes.AspNetCore.IHttpResultMapper`2.Map(`0@,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Err, static error => Through.Mapper(default(ProblemMapper), error))),

        new("M:MonadicTypes.AspNetCore.ProducesErrorAttribute.#ctor(MonadicTypes.ErrorType)",
            static () => PerCall(ErrorType.NotFound, static type => new ProducesErrorAttribute(type))),
        new("M:MonadicTypes.AspNetCore.ProducesErrorAttribute.#ctor(MonadicTypes.ErrorType,System.Int32)",
            static () => PerCall(ErrorType.NotFound, static type => new ProducesErrorAttribute(type, 410))),
        new("P:MonadicTypes.AspNetCore.ProducesErrorAttribute.ContentTypes",
            static () => PerCall(F.ProducesError, static attribute => attribute.ContentTypes)),
        new("P:MonadicTypes.AspNetCore.ProducesErrorAttribute.Description",
            static () => PerCall(F.ProducesError, static attribute => attribute.Description)),
        new("P:MonadicTypes.AspNetCore.ProducesErrorAttribute.ErrorType",
            static () => PerCall(F.ProducesError, static attribute => attribute.ErrorType)),
        new("P:MonadicTypes.AspNetCore.ProducesErrorAttribute.StatusCode",
            static () => PerCall(F.ProducesError, static attribute => attribute.StatusCode)),
        new("P:MonadicTypes.AspNetCore.ProducesErrorAttribute.Type",
            static () => PerCall(F.ProducesError, static attribute => attribute.Type)),
        new("M:MonadicTypes.AspNetCore.ProducesErrorCatalogAttribute.#ctor(MonadicTypes.ErrorType,System.String,System.String)",
            static () => PerCall(ErrorType.NotFound, static type => new ProducesErrorCatalogAttribute(type, "MISSING", "The value does not exist."))),
        new("M:MonadicTypes.AspNetCore.ProducesErrorCatalogAttribute.#ctor(MonadicTypes.ErrorType,System.String,System.String,System.Int32)",
            static () => PerCall(ErrorType.NotFound, static type => new ProducesErrorCatalogAttribute(type, "MISSING", "The value does not exist.", 410))),
        new("P:MonadicTypes.AspNetCore.ProducesErrorCatalogAttribute.ContentTypes",
            static () => PerCall(F.ProducesCatalog, static attribute => attribute.ContentTypes)),
        new("P:MonadicTypes.AspNetCore.ProducesErrorCatalogAttribute.Description",
            static () => PerCall(F.ProducesCatalog, static attribute => attribute.Description)),
        new("P:MonadicTypes.AspNetCore.ProducesErrorCatalogAttribute.Entry",
            static () => PerCall(F.ProducesCatalog, static attribute => attribute.Entry)),
        new("P:MonadicTypes.AspNetCore.ProducesErrorCatalogAttribute.StatusCode",
            static () => PerCall(F.ProducesCatalog, static attribute => attribute.StatusCode)),
        new("P:MonadicTypes.AspNetCore.ProducesErrorCatalogAttribute.Type",
            static () => PerCall(F.ProducesCatalog, static attribute => attribute.Type)),

        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``2(MonadicTypes.Result{``0,MonadicTypes.Error}@,System.Func{``0,``1},Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Ok, static result => result.ToHttpResult(static _ => F.OkResult, F.Http)),
            static () => PerCall(F.Bad, static result => result.ToHttpResult(static _ => F.OkResult, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``3(MonadicTypes.Result{``0,MonadicTypes.Error}@,``1,System.Func{``0,``1,``2},Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Ok, static result => result.ToHttpResult(1, static (_, _) => F.OkResult, F.Http)),
            static () => PerCall(F.Bad, static result => result.ToHttpResult(1, static (_, _) => F.OkResult, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``2(MonadicTypes.Result{``0,MonadicTypes.ValidationErrors}@,System.Func{``0,``1},Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.ValidationOk, static result => result.ToHttpResult(static _ => F.OkResult, F.Http)),
            static () => PerCall(F.ValidationBad, static result => result.ToHttpResult(static _ => F.OkResult, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``3(MonadicTypes.Result{``0,MonadicTypes.ValidationErrors}@,``1,System.Func{``0,``1,``2},Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.ValidationOk, static result => result.ToHttpResult(1, static (_, _) => F.OkResult, F.Http)),
            static () => PerCall(F.ValidationBad, static result => result.ToHttpResult(1, static (_, _) => F.OkResult, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``3(MonadicTypes.Result{``0,MonadicTypes.Error}@,``2,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Ok, static result => result.ToHttpResult<int, Ok<int>, OkHttp>(default, F.Http)),
            static () => PerCall(F.Bad, static result => result.ToHttpResult<int, Ok<int>, OkHttp>(default, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``3(MonadicTypes.Result{``0,MonadicTypes.ValidationErrors}@,``2,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.ValidationOk, static result => result.ToHttpResult<int, Ok<int>, OkHttp>(default, F.Http)),
            static () => PerCall(F.ValidationBad, static result => result.ToHttpResult<int, Ok<int>, OkHttp>(default, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``3(MonadicTypes.Result{``0,``1}@,System.Func{``0,``2},Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.DomainOk, static result => result.ToHttpResult(static _ => F.OkResult, F.Http)),
            static () => PerCall(F.DomainBad, static result => result.ToHttpResult(static _ => F.OkResult, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``4(MonadicTypes.Result{``0,``1}@,``2,System.Func{``0,``2,``3},Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.DomainOk, static result => result.ToHttpResult(1, static (_, _) => F.OkResult, F.Http)),
            static () => PerCall(F.DomainBad, static result => result.ToHttpResult(1, static (_, _) => F.OkResult, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``4(MonadicTypes.Result{``0,``1}@,System.Func{``0,``2},System.Func{``1,``3})",
            static () => PerCall(F.Ok, static result => result.ToHttpResult(static _ => F.OkResult, static _ => F.Problem)),
            static () => PerCall(F.Bad, static result => result.ToHttpResult(static _ => F.OkResult, static _ => F.Problem))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``5(MonadicTypes.Result{``0,``1}@,``2,System.Func{``0,``2,``3},System.Func{``1,``2,``4})",
            static () => PerCall(F.Ok, static result => result.ToHttpResult(1, static (_, _) => F.OkResult, static (_, _) => F.Problem)),
            static () => PerCall(F.Bad, static result => result.ToHttpResult(1, static (_, _) => F.OkResult, static (_, _) => F.Problem))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``5(MonadicTypes.Result{``0,``1}@,System.Func{``0,``2},``4,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Ok, static result => result.ToHttpResult<int, Error, Ok<int>, ProblemHttpResult, ProblemMapper>(static _ => F.OkResult, default, F.Http)),
            static () => PerCall(F.Bad, static result => result.ToHttpResult<int, Error, Ok<int>, ProblemHttpResult, ProblemMapper>(static _ => F.OkResult, default, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``6(MonadicTypes.Result{``0,``1}@,``2,System.Func{``0,``2,``3},``5,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Ok, static result => result.ToHttpResult<int, Error, int, Ok<int>, ProblemHttpResult, ProblemMapper>(1, static (_, _) => F.OkResult, default, F.Http)),
            static () => PerCall(F.Bad, static result => result.ToHttpResult<int, Error, int, Ok<int>, ProblemHttpResult, ProblemMapper>(1, static (_, _) => F.OkResult, default, F.Http))),
        new("M:MonadicTypes.AspNetCore.ResultHttpExtensions.ToHttpResult``6(MonadicTypes.Result{``0,``1}@,``4,``5,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Ok, static result => result.ToHttpResult<int, Error, Ok<int>, ProblemHttpResult, OkHttp, ProblemMapper>(default, default, F.Http)),
            static () => PerCall(F.Bad, static result => result.ToHttpResult<int, Error, Ok<int>, ProblemHttpResult, OkHttp, ProblemMapper>(default, default, F.Http))),
        new("M:MonadicTypes.AspNetCore.ValidationErrorProblemDetails.ToHttpResult(MonadicTypes.ValidationErrors,Microsoft.AspNetCore.Http.HttpContext)",
            static () => PerCall(F.Validation, static errors => ValidationErrorProblemDetails.ToHttpResult(errors, F.Http))),

        // Registration: a fresh options object or service collection per sample.
        new("M:MonadicTypes.AspNetCore.OpenApi.OpenApiOptionsExtensions.AddErrorCatalogs(Microsoft.AspNetCore.OpenApi.OpenApiOptions)",
            static () => Cold(static () => new OpenApiOptions(), static options => options.AddErrorCatalogs())),
        new("M:MonadicTypes.AspNetCore.OpenApi.OpenApiServiceCollectionExtensions.AddErrorCatalogOpenApi(Microsoft.Extensions.DependencyInjection.IServiceCollection)",
            static () => Cold<IServiceCollection, IServiceCollection>(static () => new ServiceCollection(), static services => services.AddErrorCatalogOpenApi())),
    ];

    private sealed class DiscardingBuilder : IEndpointConventionBuilder
    {
        public void Add(Action<EndpointBuilder> convention)
        {
        }
    }
}
