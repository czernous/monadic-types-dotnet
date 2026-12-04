namespace MonadicTypes.Tooling;

/// <summary>A public member read from metadata, with the names its XML documentation must describe.</summary>
/// <param name="DeclaringType">Display name of the declaring type.</param>
/// <param name="Signature">Display signature.</param>
/// <param name="Parameters">Names of the parameters that need a param element.</param>
/// <param name="TypeParameters">Names of the type parameters that need a typeparam element.</param>
/// <param name="ReturnsValue">Whether the member is a method that returns a value and so needs a returns element.</param>
internal readonly record struct PublicApiMember(
    string DeclaringType,
    string Signature,
    string[]? Parameters = null,
    string[]? TypeParameters = null,
    bool ReturnsValue = false);
