namespace MonadicTypes.AspNetCore.Tests;

/// <summary>
/// An error and its catalog entry describe the same failure, so each can be built from the other and a code is
/// defined once; overlapping catalogs merge into one without listing a code twice.
/// </summary>
public sealed class ErrorCatalogConversionTests
{
    [Fact]
    public void AnErrorWithAPublicMessageBecomesItsEntry()
    {
        ErrorCatalogEntry entry = Error.NotFound("ORDER_MISSING", "The order was not found.", isMessagePublic: true).ToCatalogEntry();

        Assert.Equal(new ErrorCatalogEntry(ErrorType.NotFound, "ORDER_MISSING", "The order was not found."), entry);
    }

    [Fact]
    public void AnErrorWithAPrivateMessageIsNotPublishedAsItsDescription()
    {
        Error error = Error.NotFound("ORDER_MISSING", "Order 42 missing from shard 7.", isMessagePublic: false);

        ArgumentException refused = Assert.Throws<ArgumentException>(() => error.ToCatalogEntry());
        Assert.Contains("ORDER_MISSING", refused.Message, StringComparison.Ordinal);
        Assert.Equal(
            new ErrorCatalogEntry(ErrorType.NotFound, "ORDER_MISSING", "The order was not found."),
            error.ToCatalogEntry("The order was not found."));
    }

    [Theory]
    [InlineData(422, 422)]
    [InlineData(503, 503)]
    [InlineData(1000, null)]
    public void ACustomErrorCarriesAnHttpStatusIntoItsEntry(int numericType, int? status) =>
        Assert.Equal(status, Error.Custom(numericType, "QUOTA", "Quota exceeded.", isMessagePublic: true).ToCatalogEntry().StatusCode);

    [Fact]
    public void AnEntryBecomesAnErrorWithItsDescriptionAsAPublicMessage()
    {
        Error error = new ErrorCatalogEntry(ErrorType.Conflict, "ORDER_LOCKED", "The order is locked.").ToError();

        Assert.Equal((ErrorType.Conflict, "ORDER_LOCKED", "The order is locked.", true), (error.Type, error.Code, error.Message, error.IsMessagePublic));
    }

    [Fact]
    public void ACustomEntryNeedsAStatusToBecomeAnError()
    {
        Error error = new ErrorCatalogEntry(ErrorType.Custom, "QUOTA", "Quota exceeded.", 429).ToError();

        Assert.Equal((ErrorType.Custom, 429), (error.Type, error.NumericType));
        _ = Assert.Throws<InvalidOperationException>(() => new ErrorCatalogEntry(ErrorType.Custom, "QUOTA", "Quota exceeded.").ToError());
    }

    [Fact]
    public void AnEntryWhoseStatusOverridesItsCategoryIsRefused()
    {
        // A Conflict renders as 409; an entry that publishes 412 for the same code would become an error the
        // caller receives as 409, the documented-versus-received mismatch a catalog exists to prevent.
        InvalidOperationException refused = Assert.Throws<InvalidOperationException>(
            static () => new ErrorCatalogEntry(ErrorType.Conflict, "STALE", "Reload the resource.", 412).ToError());

        Assert.Contains("STALE", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEntryWhoseStatusMatchesItsCategoryStillBecomesAnError() =>
        Assert.Equal(
            ErrorType.Conflict,
            new ErrorCatalogEntry(ErrorType.Conflict, "STALE", "Reload the resource.", 409).ToError().Type);

    [Fact]
    public void AnErrorRoundTripsThroughItsEntry()
    {
        Error original = Error.Conflict("ORDER_LOCKED", "The order is locked.", isMessagePublic: true);

        Assert.Equal(original, original.ToCatalogEntry().ToError());
    }

    [Fact]
    public void MergingKeepsEachIdenticalEntryOnceInFirstSeenOrder()
    {
        ErrorCatalogEntry missing = new(ErrorType.NotFound, "ORDER_MISSING", "The order was not found.");
        ErrorCatalogEntry locked = new(ErrorType.Conflict, "ORDER_LOCKED", "The order is locked.");
        ErrorCatalogEntry late = new(ErrorType.Gone, "ORDER_EXPIRED", "The order has expired.");

        ErrorCatalogMetadata merged = ErrorCatalogMetadata.Merge(new ErrorCatalogMetadata([missing, locked]), new ErrorCatalogMetadata([locked, late, missing]));

        Assert.Equal([missing, locked, late], merged.AsSpan().ToArray());
    }

    [Fact]
    public void MergingRefusesTwoDifferentEntriesForOneCode()
    {
        ErrorCatalogMetadata first = new([new ErrorCatalogEntry(ErrorType.NotFound, "ORDER_MISSING", "The order was not found.")]);
        ErrorCatalogMetadata second = new([new ErrorCatalogEntry(ErrorType.Gone, "ORDER_MISSING", "The order was removed.")]);

        ArgumentException refused = Assert.Throws<ArgumentException>(() => ErrorCatalogMetadata.Merge(first, second));
        Assert.Contains("ORDER_MISSING", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MergingManyCatalogsStillFindsADuplicate()
    {
        ErrorCatalogMetadata[] catalogs =
        [
            .. Enumerable.Range(0, 20).Select(static index => new ErrorCatalogMetadata(
                [new ErrorCatalogEntry(ErrorType.Failure, "CODE_" + index.ToString(System.Globalization.CultureInfo.InvariantCulture), "Failure.")])),
            new ErrorCatalogMetadata([new ErrorCatalogEntry(ErrorType.Conflict, "CODE_7", "Different.")]),
        ];

        _ = Assert.Throws<ArgumentException>(() => ErrorCatalogMetadata.Merge(catalogs));
        Assert.Equal(20, ErrorCatalogMetadata.Merge(catalogs.AsSpan(0, 20)).Count);
    }

    [Fact]
    public void MergingNothingIsRefused() =>
        Assert.Throws<ArgumentException>(static () => ErrorCatalogMetadata.Merge());
}
