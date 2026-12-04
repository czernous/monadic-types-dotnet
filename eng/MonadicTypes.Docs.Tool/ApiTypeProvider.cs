using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace MonadicTypes.Tooling;

internal sealed class ApiTypeProvider(MetadataReader metadata) : ISignatureTypeProvider<ApiType, GenericContext>
{
    private static readonly string[] TypeParameterDocumentation =
    [
        "`0", "`1", "`2", "`3", "`4", "`5", "`6", "`7",
        "`8", "`9", "`10", "`11", "`12", "`13", "`14", "`15",
    ];
    private static readonly string[] MethodParameterDocumentation =
    [
        "``0", "``1", "``2", "``3", "``4", "``5", "``6", "``7",
        "``8", "``9", "``10", "``11", "``12", "``13", "``14", "``15",
    ];
    private readonly MetadataReader _metadata = metadata;
    private readonly ApiType[] _definitions = new ApiType[metadata.TypeDefinitions.Count + 1];
    private readonly ApiType[] _references = new ApiType[metadata.TypeReferences.Count + 1];

    public string DocumentationName(TypeDefinitionHandle handle) =>
        GetTypeFromDefinitionCore(handle).Documentation;

    public ApiType GetArrayType(ApiType elementType, ArrayShape shape)
    {
        string rank = shape.Rank is 1 ? "[]" : "[" + new string(',', shape.Rank - 1) + "]";
        return new ApiType(elementType.Documentation + rank, elementType.Display + rank, IsNullableCapable: true);
    }

    public ApiType GetByReferenceType(ApiType elementType) => elementType.MakeByRef();

    public ApiType GetFunctionPointerType(MethodSignature<ApiType> signature) =>
        new("System.IntPtr", "delegate*");

    public ApiType GetGenericInstantiation(ApiType genericType, ImmutableArray<ApiType> typeArguments) => new(
            FormatGenericType(genericType.Documentation, typeArguments, documentation: true),
            FormatGenericType(genericType.Display, typeArguments, documentation: false),
            genericType.IsNullableCapable);

    public ApiType GetGenericMethodParameter(GenericContext genericContext, int index) =>
        new(GenericParameterDocumentation(MethodParameterDocumentation, "``", index), genericContext.MethodParameters[index], IsNullableCapable: true);

    public ApiType GetGenericTypeParameter(GenericContext genericContext, int index) =>
        new(GenericParameterDocumentation(TypeParameterDocumentation, "`", index), genericContext.TypeParameters[index], IsNullableCapable: true);

    public ApiType GetModifiedType(ApiType modifier, ApiType unmodifiedType, bool isRequired) => unmodifiedType;

    public ApiType GetPinnedType(ApiType elementType) => elementType;

    public ApiType GetPointerType(ApiType elementType) =>
        new(elementType.Documentation + "*", elementType.Display + "*");

    [SuppressMessage("Style", "IDE0072:Add missing cases to switch expression", Justification = "The default arm deliberately covers every other value of a large framework enum; listing those values would add arms with no behaviour.")]
    public ApiType GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
    {
        PrimitiveTypeCode.Boolean => new("System.Boolean", "bool"),
        PrimitiveTypeCode.Byte => new("System.Byte", "byte"),
        PrimitiveTypeCode.Char => new("System.Char", "char"),
        PrimitiveTypeCode.Double => new("System.Double", "double"),
        PrimitiveTypeCode.Int16 => new("System.Int16", "short"),
        PrimitiveTypeCode.Int32 => new("System.Int32", "int"),
        PrimitiveTypeCode.Int64 => new("System.Int64", "long"),
        PrimitiveTypeCode.IntPtr => new("System.IntPtr", "nint"),
        PrimitiveTypeCode.Object => new("System.Object", "object", IsNullableCapable: true),
        PrimitiveTypeCode.SByte => new("System.SByte", "sbyte"),
        PrimitiveTypeCode.Single => new("System.Single", "float"),
        PrimitiveTypeCode.String => new("System.String", "string", IsNullableCapable: true),
        PrimitiveTypeCode.UInt16 => new("System.UInt16", "ushort"),
        PrimitiveTypeCode.UInt32 => new("System.UInt32", "uint"),
        PrimitiveTypeCode.UInt64 => new("System.UInt64", "ulong"),
        PrimitiveTypeCode.UIntPtr => new("System.UIntPtr", "nuint"),
        PrimitiveTypeCode.Void => new("System.Void", "void"),
        _ => new("System.Object", "object"),
    };

    public ApiType GetSZArrayType(ApiType elementType) =>
        new(elementType.Documentation + "[]", elementType.Display + "[]", IsNullableCapable: true);

    public ApiType GetTypeFromDefinition(
        MetadataReader reader,
        TypeDefinitionHandle handle,
        byte rawTypeKind)
    {
        ApiType type = GetTypeFromDefinitionCore(handle);
        return rawTypeKind is (byte)SignatureTypeKind.Class
            ? type with { IsNullableCapable = true }
            : type;
    }

    public ApiType GetTypeFromReference(
        MetadataReader reader,
        TypeReferenceHandle handle,
        byte rawTypeKind)
    {
        int row = MetadataTokens.GetRowNumber(handle);
        ApiType type = _references[row];
        if (type.Documentation is null)
        {
            TypeReference reference = reader.GetTypeReference(handle);
            string name = reader.GetString(reference.Name);
            string documentation = reference.ResolutionScope.Kind is HandleKind.TypeReference
                ? string.Concat(
                    GetTypeFromReference(reader, (TypeReferenceHandle)reference.ResolutionScope, 0).Documentation,
                    ".",
                    name)
                : QualifiedName(reader.GetString(reference.Namespace), name);
            type = new ApiType(documentation, ShortDisplayName(documentation));
            _references[row] = type;
        }

        return rawTypeKind is (byte)SignatureTypeKind.Class
            ? type with { IsNullableCapable = true }
            : type;
    }

    public ApiType GetTypeFromSpecification(
        MetadataReader reader,
        GenericContext genericContext,
        TypeSpecificationHandle handle,
        byte rawTypeKind) => reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);

    [SuppressMessage("Style", "IDE0072:Add missing cases to switch expression", Justification = "The default arm deliberately covers every other value of a large framework enum; listing those values would add arms with no behaviour.")]
    public ApiType GetTypeFromHandle(MetadataReader reader, EntityHandle handle, GenericContext context) => handle.Kind switch
    {
        HandleKind.TypeDefinition => GetTypeFromDefinition(reader, (TypeDefinitionHandle)handle, 0),
        HandleKind.TypeReference => GetTypeFromReference(reader, (TypeReferenceHandle)handle, 0),
        HandleKind.TypeSpecification => GetTypeFromSpecification(reader, context, (TypeSpecificationHandle)handle, 0),
        _ => new ApiType("System.Object", "object"),
    };

    private static string StripArity(string value)
    {
        int arity = value.LastIndexOf('`');
        return arity < 0 ? value : value[..arity];
    }

    private static string GenericParameterDocumentation(string[] cache, string prefix, int index) =>
        index < cache.Length
            ? cache[index]
            : string.Concat(prefix, index.ToString(CultureInfo.InvariantCulture));

    [SuppressMessage("Correctness", "IDISP001:Dispose created", Justification = "The builder is disposed in a finally block; a using declaration cannot be passed by ref to the append helpers.")]
    private static string FormatGenericType(
        string genericType,
        ImmutableArray<ApiType> typeArguments,
        bool documentation)
    {
        Span<char> initial = stackalloc char[256];
        PooledTextBuilder builder = new(initial);
        try
        {
            builder.Append(StripArity(genericType));
            builder.Append(documentation ? '{' : '<');
            for (int index = 0; index < typeArguments.Length; index++)
            {
                if (index is not 0)
                {
                    builder.Append(documentation ? "," : ", ");
                }

                builder.Append(documentation
                    ? typeArguments[index].Documentation
                    : typeArguments[index].Display);
            }

            builder.Append(documentation ? '}' : '>');
            return builder.ToString();
        }
        finally
        {
            builder.Dispose();
        }
    }

    private static string ShortDisplayName(string documentation)
    {
        int separator = documentation.LastIndexOfAny(['.', '+']);
        string name = separator < 0 ? documentation : documentation[(separator + 1)..];
        return StripArity(name);
    }

    private ApiType GetTypeFromDefinitionCore(TypeDefinitionHandle handle)
    {
        int row = MetadataTokens.GetRowNumber(handle);
        ApiType cached = _definitions[row];
        if (cached.Documentation is not null)
        {
            return cached;
        }

        MetadataReader reader = _metadata;
        TypeDefinition definition = reader.GetTypeDefinition(handle);
        string name = reader.GetString(definition.Name);
        TypeDefinitionHandle declaring = definition.GetDeclaringType();
        string documentation = !declaring.IsNil
            ? $"{GetTypeFromDefinitionCore(declaring).Documentation}.{name}"
            : QualifiedName(reader.GetString(definition.Namespace), name);
        cached = new ApiType(documentation, ShortDisplayName(documentation));
        _definitions[row] = cached;
        return cached;
    }

    private static string QualifiedName(string @namespace, string name) =>
        @namespace.Length is 0 ? name : $"{@namespace}.{name}";
}
