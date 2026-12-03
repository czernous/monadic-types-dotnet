namespace MonadicTypes.Tooling;

internal sealed class PackageNavigation
{
    public required string PackageAnchor { get; init; }
    public required string[] TypeAnchors { get; init; }
    public required string[] FamilyAnchors { get; init; }
    public required string[] OverloadAnchors { get; init; }

    public static PackageNavigation Create(PackageDocumentation package)
    {
        int count = package.Members.Count;
        string[] typeAnchors = new string[count];
        string[] familyAnchors = new string[count];
        string[] overloadAnchors = new string[count];
        string? previousType = null;
        string? previousName = null;
        string typeAnchor = string.Empty;
        string familyAnchor = string.Empty;
        for (int index = 0; index < count; index++)
        {
            DocumentedMember member = package.Members[index];
            if (!string.Equals(previousType, member.DeclaringType, StringComparison.Ordinal))
            {
                previousType = member.DeclaringType;
                previousName = null;
                typeAnchor = DocumentationOutput.CreateMarkdownAnchor("Type: ", member.DeclaringType);
            }

            if (member.IsType)
            {
                familyAnchor = typeAnchor;
            }
            else if (!string.Equals(previousName, member.Name, StringComparison.Ordinal))
            {
                previousName = member.Name;
                familyAnchor = DocumentationOutput.CreateMarkdownAnchor(
                    "Member: ",
                    member.DeclaringType,
                    ".",
                    member.Name);
            }

            typeAnchors[index] = typeAnchor;
            familyAnchors[index] = familyAnchor;
            overloadAnchors[index] = member.IsType
                ? typeAnchor
                : DocumentationOutput.CreateMarkdownAnchor(
                    "Overload: ",
                    member.Signature,
                    " on ",
                    member.DeclaringType);
        }

        return new PackageNavigation
        {
            PackageAnchor = DocumentationOutput.CreateMarkdownAnchor("Package ", package.PackageId),
            TypeAnchors = typeAnchors,
            FamilyAnchors = familyAnchors,
            OverloadAnchors = overloadAnchors,
        };
    }
}
