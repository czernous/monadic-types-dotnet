using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes;

/// <summary>Controls whether an error's diagnostic message is written to telemetry.</summary>
/// <remarks>
/// This policy applies only to the <c language="text">error.message</c> activity tag. Retained
/// exception causes are still recorded as exception events.
/// </remarks>
/// <example>
/// <code language="csharp">
/// ErrorTelemetry.Record(Activity.Current, error, ErrorActivityStatusPolicy.Automatic, ErrorTelemetryMessagePolicy.Omit);
/// </code>
/// </example>
[SuppressMessage("Design", "CA1028:Enum Storage should be Int32", Justification = "The byte underlying type is published API and keeps the values that embed it compact; widening it would be a breaking change (do not erode the developer surface).")]
public enum ErrorTelemetryMessagePolicy : byte
{
    /// <summary>Writes only messages marked public by the error.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorTelemetryMessagePolicy policy = ErrorTelemetryMessagePolicy.PublicOnly;
    /// </code>
    /// </example>
    PublicOnly = 0,

    /// <summary>Writes the diagnostic message regardless of its transport visibility.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorTelemetryMessagePolicy policy = ErrorTelemetryMessagePolicy.Include;
    /// </code>
    /// </example>
    Include = 1,

    /// <summary>Omits the diagnostic message from telemetry.</summary>
    /// <example>
    /// <code language="csharp">
    /// ErrorTelemetryMessagePolicy policy = ErrorTelemetryMessagePolicy.Omit;
    /// </code>
    /// </example>
    Omit = 2,
}
