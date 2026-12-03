using System.Diagnostics.CodeAnalysis;

namespace MonadicTypes.PackageSmoke;

internal static partial class PackageOperations
{
    [GenerateValueFunction]
    public static Result<long, Error> Widen(int value) => Result<long, Error>.Ok(value + 1L);

    /// <summary>Returns a value from the XML-projection compatibility endpoint.</summary>
    [SuppressMessage("Major Code Smell", "S3400:Methods should not return constants", Justification = "It is mapped as an endpoint, and the smoke test checks the documentation its method declaration projects; a constant has no declaration to project.")]
    public static int DocumentedEndpoint() => 1;

    [GenerateValueFunction]
    public static ValueTask<long> IncrementAsync(int value) => ValueTask.FromResult(value + 1L);
}
