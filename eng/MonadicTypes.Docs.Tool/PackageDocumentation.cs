namespace MonadicTypes.Tooling;

internal sealed class PackageDocumentation
{
    public required string PackageId { get; init; }
    public required string ProjectName { get; init; }
    public required List<DocumentedMember> Members { get; init; }
    public required string RepositoryUrl { get; init; }

    public PackageNavigation Navigation => field ??= PackageNavigation.Create(this);
}
