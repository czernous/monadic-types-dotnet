using Microsoft.Extensions.DependencyInjection;

namespace MonadicTypes.AspNetCore.OpenApi;

/// <summary>Registers reflection-free error-catalog OpenAPI services.</summary>
/// <example>
/// <code language="csharp">
/// builder.Services.AddErrorCatalogOpenApi();
/// </code>
/// </example>
public static class OpenApiServiceCollectionExtensions
{
    /// <summary>Error-catalog OpenAPI registration for a service collection.</summary>
    /// <param name="services">Service collection to register into.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds OpenAPI error-catalog transformation and source-generated JSON metadata for
        /// the problem payload returned by <c language="csharp">ProblemHttpResult</c>.
        /// </summary>
        /// <example>
        /// <code language="csharp">
        /// builder.Services.AddErrorCatalogOpenApi();
        /// </code>
        /// </example>
        /// <returns>The same service collection for continued configuration.</returns>
        public IServiceCollection AddErrorCatalogOpenApi()
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = services.ConfigureHttpJsonOptions(static options =>
                options.SerializerOptions.TypeInfoResolverChain.Insert(
                    0,
                    ErrorCatalogJsonSerializerContext.Default));
            return services.AddOpenApi(static options => options.AddErrorCatalogs());
        }
    }
}
