namespace MonadicTypes.Tooling;

internal readonly record struct ApiType(
    string Documentation,
    string Display,
    bool IsNullableCapable = false)
{
    public ApiType MakeByRef() => new(Documentation + "@", "ref " + Display, IsNullableCapable);
}
