namespace MonadicTypes.AspNetCore;

/// <summary>The rules this package applies to an <see cref="ErrorType"/> it is handed.</summary>
internal static class ErrorCategories
{
    /// <summary>The number of 32-bit words a set over every possible <see cref="ErrorType"/> value needs.</summary>
    internal const int SetWords = (byte.MaxValue + 1) / 32;

    /// <summary>Whether <paramref name="type"/> is a category an endpoint or catalog may name.</summary>
    /// <param name="type">The category to check.</param>
    /// <returns><see langword="true"/> for an initialized built-in or custom category.</returns>
    internal static bool IsNameable(ErrorType type) => type is >= ErrorType.Failure and <= ErrorType.NotImplemented;

    /// <summary>Adds <paramref name="type"/> to a set and reports whether it was new.</summary>
    /// <param name="seen">The set: <see cref="SetWords"/> words, zeroed before the first call.</param>
    /// <param name="type">The category to add.</param>
    /// <returns><see langword="true"/> when the set did not already hold <paramref name="type"/>.</returns>
    internal static bool Add(Span<uint> seen, ErrorType type)
    {
        int index = (int)type;
        ref uint word = ref seen[index >> 5];
        uint bit = 1u << (index & 31);
        bool added = (word & bit) is 0;
        word |= bit;
        return added;
    }
}
