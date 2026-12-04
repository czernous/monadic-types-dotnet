namespace MonadicTypes.Tooling;

internal readonly record struct DocumentedMember(
    string Id,
    string Summary,
    string XmlExample,
    string DisplaySignature = "",
    string DisplayDeclaringType = "",
    string Remarks = "",
    string Returns = "",
    ApiExceptionDocumentation[]? Exceptions = null,
    ApiNamedDocumentation[]? Parameters = null,
    ApiNamedDocumentation[]? TypeParameters = null,
    string[]? ExpectedParameters = null,
    string[]? ExpectedTypeParameters = null,
    bool ExpectsReturns = false,
    bool ExampleHasCode = false,
    string OnlyOn = "")
{
    public string Label { get; } = DocumentationIdentity.MemberLabel(Id);
    public string DeclaringType { get; } = DisplayDeclaringType.Length is 0
        ? DocumentationIdentity.DeclaringType(Id)
        : DisplayDeclaringType;
    public string Name { get; } = DocumentationIdentity.MemberName(Id);
    public string Signature { get; } = DisplaySignature.Length is 0
        ? DocumentationIdentity.Signature(Id)
        : DisplaySignature;
    public bool IsType => Id is ['T', ':', ..];
}
