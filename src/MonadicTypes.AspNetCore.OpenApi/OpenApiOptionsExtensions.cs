using Microsoft.AspNetCore.OpenApi;

namespace MonadicTypes.AspNetCore.OpenApi;

/// <summary>Registers MonadicTypes error-catalog document generation.</summary>
/// <example>
/// <code language="csharp">
/// builder.Services.AddOpenApi(static options =&gt; options.AddErrorCatalogs());
/// </code>
/// </example>
public static class OpenApiOptionsExtensions
{
    /// <summary>Error-catalog configuration for an OpenAPI document.</summary>
    /// <param name="options">OpenAPI options to configure.</param>
    extension(OpenApiOptions options)
    {
        /// <summary>
        /// Adds the explicit endpoint error-catalog transformer without reflection or DI activation.
        /// </summary>
        /// <example>
        /// <code language="csharp">
        /// builder.Services.AddOpenApi(static options =&gt; options.AddErrorCatalogs());
        /// </code>
        /// </example>
        /// <returns>The same options instance for continued configuration.</returns>
        public OpenApiOptions AddErrorCatalogs()
        {
            ArgumentNullException.ThrowIfNull(options);
            return options.AddOperationTransformer(ErrorCatalogOpenApiTransformer.Instance);
        }
    }
}
