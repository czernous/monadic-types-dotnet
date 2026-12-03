using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes;

/// <summary>Controls whether recording an error changes the current activity status.</summary>
/// <example>
/// <code language="csharp">
/// ErrorActivityStatusPolicy policy = ErrorActivityStatusPolicy.Automatic;
/// </code>
/// </example>
[SuppressMessage("Design", "CA1028:Enum Storage should be Int32", Justification = "The byte underlying type is published API and keeps the values that embed it compact; widening it would be a breaking change (do not erode the developer surface).")]
public enum ErrorActivityStatusPolicy : byte
{
    /// <summary>
    /// Marks categories that normally represent server failures as errors. A custom error is marked unless its
    /// numeric type is an HTTP client status (400-499), which the HTTP boundary answers as the caller's outcome.
    /// </summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorActivityStatusPolicy policy = ErrorActivityStatusPolicy.Automatic;
    /// </code>
    /// </example>
    Automatic = 0,

    /// <summary>Records error tags and events without changing the activity status.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorActivityStatusPolicy policy = ErrorActivityStatusPolicy.Preserve;
    /// </code>
    /// </example>
    Preserve = 1,

    /// <summary>Marks every recorded error category as an activity error.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorActivityStatusPolicy policy = ErrorActivityStatusPolicy.MarkError;
    /// </code>
    /// </example>
    MarkError = 2,
}
