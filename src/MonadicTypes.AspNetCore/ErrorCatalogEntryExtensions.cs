namespace MonadicTypes.AspNetCore;

/// <summary>Builds the catalog entry that documents an error, so a code is defined once.</summary>
/// <example>
/// <code language="csharp">
/// ErrorCatalogMetadata errors = new([OrderErrors.Missing.ToCatalogEntry(), OrderErrors.Locked.ToCatalogEntry()]);
/// </code>
/// </example>
public static class ErrorCatalogEntryExtensions
{
    /// <summary>Catalog entries built from an error.</summary>
    /// <param name="error">The error the entry documents.</param>
    extension(Error error)
    {
        /// <summary>
        /// Builds the catalog entry for this error, publishing its message as the description. A catalog is published
        /// in the API description, so only a message the error marks public may be used; pass a description otherwise.
        /// </summary>
        /// <remarks>
        /// A <see cref="ErrorType.Custom"/> error whose <see cref="Error.NumericType"/> is an HTTP error status (400-599)
        /// carries it as the entry's status code.
        /// </remarks>
        /// <example>
        /// <code language="csharp">
        /// ErrorCatalogEntry entry = OrderErrors.Locked.ToCatalogEntry();
        /// </code>
        /// </example>
        /// <returns>The entry with the error's category, code and message.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="error"/> is null.</exception>
        /// <exception cref="ArgumentException">The error's message is not public.</exception>
        public ErrorCatalogEntry ToCatalogEntry()
        {
            ArgumentNullException.ThrowIfNull(error);
            return error.IsMessagePublic
                ? error.ToCatalogEntry(error.Message)
                : throw new ArgumentException(
                    $"The message of error '{error.Code}' is not public, so it cannot be published as a catalog description; pass a description instead.",
                    nameof(error));
        }

        /// <summary>Builds the catalog entry for this error with a published description of its own.</summary>
        /// <remarks>
        /// A <see cref="ErrorType.Custom"/> error whose <see cref="Error.NumericType"/> is an HTTP error status (400-599)
        /// carries it as the entry's status code.
        /// </remarks>
        /// <example>
        /// <code language="csharp">
        /// ErrorCatalogEntry entry = error.ToCatalogEntry("The order was not found.");
        /// </code>
        /// </example>
        /// <param name="description">The description to publish; must not be null, empty or whitespace.</param>
        /// <returns>The entry with the error's category and code, and <paramref name="description"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="error"/> is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="description"/> is null, empty or whitespace.</exception>
        public ErrorCatalogEntry ToCatalogEntry(string description)
        {
            ArgumentNullException.ThrowIfNull(error);
            return error.Type is ErrorType.Custom && error.NumericType is >= 400 and <= 599
                ? new ErrorCatalogEntry(error.Type, error.Code, description, error.NumericType)
                : new ErrorCatalogEntry(error.Type, error.Code, description);
        }
    }
}
