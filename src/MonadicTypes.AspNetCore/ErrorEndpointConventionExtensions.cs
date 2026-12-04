using Microsoft.AspNetCore.Builder;

namespace MonadicTypes.AspNetCore;

/// <summary>Provides reflection-free error response metadata for Minimal API endpoints.</summary>
/// <example>
/// <code language="csharp">
/// app.MapGet("/orders/{id}", GetOrder).ProducesErrors(ErrorType.NotFound);
/// </code>
/// </example>
public static class ErrorEndpointConventionExtensions
{
    /// <summary>Declares the error responses an endpoint can return.</summary>
    /// <typeparam name="TBuilder">Endpoint convention builder type, preserved for chaining.</typeparam>
    /// <param name="builder">Endpoint builder to annotate.</param>
    extension<TBuilder>(TBuilder builder) where TBuilder : IEndpointConventionBuilder
    {
        /// <summary>Adds one problem response metadata entry for each error category.</summary>
        /// <example>
        /// <code language="csharp">
        /// app.MapGet("/users/{id}", GetUser).ProducesErrors(ErrorType.NotFound, ErrorType.Unavailable);
        /// </code>
        /// </example>
        /// <param name="errorTypes">The categories the endpoint can return.</param>
        /// <returns>The same endpoint builder for continued convention composition.</returns>
        /// <exception cref="ArgumentOutOfRangeException">An element of <paramref name="errorTypes"/> is not an initialized built-in category.</exception>
        public TBuilder ProducesErrors(params ReadOnlySpan<ErrorType> errorTypes)
        {
            Span<uint> seenTypes = stackalloc uint[ErrorCategories.SetWords];
            foreach (ErrorType errorType in errorTypes)
            {
                if (!ErrorCategories.IsNameable(errorType))
                {
                    throw new ArgumentOutOfRangeException(nameof(errorTypes), errorType, "Invalid error category.");
                }

                if (ErrorCategories.Add(seenTypes, errorType))
                {
                    _ = builder.WithMetadata(new ProducesErrorAttribute(errorType));
                }
            }

            return builder;
        }

        /// <summary>
        /// Adds stable error-code metadata and corresponding problem responses to an endpoint.
        /// </summary>
        /// <example>
        /// <code language="csharp">
        /// app.MapGet("/users/{id}", GetUser).ProducesErrorCatalog(new(ErrorType.NotFound, "USER_NOT_FOUND", "User not found."));
        /// </code>
        /// </example>
        /// <param name="entries">The public errors the endpoint can return.</param>
        /// <returns>The same endpoint builder for continued convention composition.</returns>
        public TBuilder ProducesErrorCatalog(params ReadOnlySpan<ErrorCatalogEntry> entries)
        {
            ErrorCatalogMetadata catalog = new(entries);
            _ = builder.WithMetadata(catalog);

            ReadOnlySpan<ErrorCatalogEntry> ownedEntries = catalog.AsSpan();
            Span<ulong> seenStatuses = stackalloc ulong[4];
            seenStatuses.Clear();
            for (int index = 0; index < ownedEntries.Length; index++)
            {
                ErrorCatalogEntry entry = ownedEntries[index];
                int status = entry.StatusCode ?? ErrorProblemDetails.GetStatusCode(entry.Type);
                int offset = status - 400;
                ulong bit = 1UL << (offset & 63);
                ref ulong seen = ref seenStatuses[offset >> 6];
                if ((seen & bit) is 0)
                {
                    seen |= bit;
                    _ = builder.WithMetadata(new ProducesErrorAttribute(entry.Type, status));
                }
            }

            return builder;
        }
    }
}
