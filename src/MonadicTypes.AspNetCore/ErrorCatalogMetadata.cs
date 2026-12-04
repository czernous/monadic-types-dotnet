using System.Buffers;
using System.Numerics;

namespace MonadicTypes.AspNetCore;

/// <summary>Owns the immutable error catalog attached to one endpoint.</summary>
/// <example>
/// <code language="csharp">
/// ErrorCatalogMetadata metadata = new([new(ErrorType.NotFound, "USER_NOT_FOUND", "User not found.")]);
/// </code>
/// </example>
public sealed class ErrorCatalogMetadata
{
    private const int LinearScanThreshold = 8;
    private const int MaxProbeLength = 8;
    private const int MaxStackBuckets = 512;

    private readonly ErrorCatalogEntry[] _entries;

    /// <summary>Copies and validates a non-empty endpoint error catalog.</summary>
    /// <param name="entries">The public errors the endpoint can return.</param>
    /// <example>
    /// <code language="csharp">
    /// ErrorCatalogMetadata metadata = new(entries);
    /// </code>
    /// </example>
    public ErrorCatalogMetadata(ReadOnlySpan<ErrorCatalogEntry> entries)
    {
        if (entries.IsEmpty)
        {
            throw new ArgumentException("At least one error catalog entry is required.", nameof(entries));
        }

        _entries = entries.ToArray();
        ValidateEntries(_entries);
    }

    internal static void ValidateEntries(ReadOnlySpan<ErrorCatalogEntry> entries)
    {
        if (entries.Length is <= LinearScanThreshold)
        {
            ValidateEntriesLinear(entries);
            return;
        }

        int bucketCount = GetBucketCount(entries.Length);
        int[]? rented = bucketCount <= MaxStackBuckets ? null : ArrayPool<int>.Shared.Rent(bucketCount);
        Span<int> buckets = rented is null
            ? stackalloc int[bucketCount]
            : rented.AsSpan(0, bucketCount);
        buckets.Clear();

        try
        {
            int bucketMask = bucketCount - 1;
            for (int index = 0; index < entries.Length; index++)
            {
                entries[index].EnsureInitialized(nameof(entries));
                string code = entries[index].Code;
                int slot = StringComparer.Ordinal.GetHashCode(code) & bucketMask;
                int probes = 0;
                while (buckets[slot] is not 0)
                {
                    int previous = buckets[slot] - 1;
                    if (string.Equals(entries[previous].Code, code, StringComparison.Ordinal))
                    {
                        throw new ArgumentException($"Duplicate error code '{code}'.", nameof(entries));
                    }

                    if (++probes is > MaxProbeLength)
                    {
                        ValidateEntriesLinear(entries);
                        return;
                    }

                    slot = (slot + 1) & bucketMask;
                }

                buckets[slot] = index + 1;
            }
        }
        finally
        {
            if (rented is not null)
            {
                ArrayPool<int>.Shared.Return(rented);
            }
        }
    }

    private static void ValidateEntriesLinear(ReadOnlySpan<ErrorCatalogEntry> entries)
    {
        for (int index = 0; index < entries.Length; index++)
        {
            entries[index].EnsureInitialized(nameof(entries));
            string code = entries[index].Code;
            for (int previous = 0; previous < index; previous++)
            {
                if (code.Equals(entries[previous].Code, StringComparison.Ordinal))
                {
                    throw new ArgumentException($"Duplicate error code '{code}'.", nameof(entries));
                }
            }
        }
    }

    private static int GetBucketCount(int entryCount)
    {
        uint required = checked((uint)entryCount * 2u);
        uint bucketCount = BitOperations.RoundUpToPowerOf2(required);
        return bucketCount is 0 or > int.MaxValue
            ? throw new ArgumentException("The error catalog is too large.", nameof(entryCount))
            : (int)bucketCount;
    }

    /// <summary>
    /// Merges catalogs that may overlap - an endpoint that performs several operations, each with its own catalog -
    /// into one. An entry that appears in several catalogs is kept once, at its first position; two different entries
    /// for the same code are refused, since a caller could not tell which one applies.
    /// </summary>
    /// <remarks>Runs once, at endpoint registration; it is not built for a request path.</remarks>
    /// <example>
    /// <code language="csharp">
    /// ErrorCatalogMetadata errors = ErrorCatalogMetadata.Merge(OrderErrors.Lookup, OrderErrors.Locking);
    /// </code>
    /// </example>
    /// <param name="catalogs">The catalogs to merge; at least one, none null.</param>
    /// <returns>A catalog holding every distinct entry, in first-seen order.</returns>
    /// <exception cref="ArgumentException">
    /// No catalog is given, or two different entries share a code.
    /// </exception>
    /// <exception cref="ArgumentNullException">A catalog is null.</exception>
    public static ErrorCatalogMetadata Merge(params ReadOnlySpan<ErrorCatalogMetadata> catalogs)
    {
        if (catalogs.IsEmpty)
        {
            throw new ArgumentException("At least one error catalog is required.", nameof(catalogs));
        }

        int total = 0;
        foreach (ErrorCatalogMetadata catalog in catalogs)
        {
            if (catalog is null)
            {
                throw new ArgumentNullException(nameof(catalogs), "A catalog to merge is null.");
            }

            total += catalog.Count;
        }

        ErrorCatalogEntry[] merged = new ErrorCatalogEntry[total];
        Dictionary<string, int>? positions = total > LinearScanThreshold ? new(total, StringComparer.Ordinal) : null;
        int count = 0;
        foreach (ErrorCatalogMetadata catalog in catalogs)
        {
            foreach (ErrorCatalogEntry entry in catalog._entries)
            {
                int existing = positions is null ? IndexOfCode(merged.AsSpan(0, count), entry.Code) : PositionOf(positions, entry.Code);
                if (existing >= 0)
                {
                    if (merged[existing] != entry)
                    {
                        throw new ArgumentException($"Two different catalog entries share the error code '{entry.Code}'.", nameof(catalogs));
                    }

                    continue;
                }

                positions?.Add(entry.Code, count);
                merged[count++] = entry;
            }
        }

        return new ErrorCatalogMetadata(merged.AsSpan(0, count));
    }

    private static int IndexOfCode(ReadOnlySpan<ErrorCatalogEntry> entries, string code)
    {
        for (int index = 0; index < entries.Length; index++)
        {
            if (string.Equals(entries[index].Code, code, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }

    private static int PositionOf(Dictionary<string, int> positions, string code) =>
        positions.TryGetValue(code, out int position) ? position : -1;

    /// <summary>Gets the number of catalog entries.</summary>
    /// <example>
    /// <code language="csharp">
    /// int count = metadata.Count;
    /// </code>
    /// </example>
    public int Count => _entries.Length;

    /// <summary>Returns a zero-allocation view over the owned entries.</summary>
    /// <example>
    /// <code language="csharp">
    /// ReadOnlySpan&lt;ErrorCatalogEntry&gt; entries = metadata.AsSpan();
    /// </code>
    /// </example>
    /// <returns>A read-only view over the catalog entries, in declaration order.</returns>
    public ReadOnlySpan<ErrorCatalogEntry> AsSpan() => _entries;
}
