using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace MonadicTypes.Tooling;

internal static class PublicApiReader
{
    public static Dictionary<string, PublicApiMember> Read(string assemblyPath)
    {
        using FileStream stream = File.OpenRead(assemblyPath);
        using PEReader pe = new(stream);
        MetadataReader metadata = pe.GetMetadataReader();
        ApiTypeProvider provider = new(metadata);
        Dictionary<string, PublicApiMember> members = new(metadata.TypeDefinitions.Count, StringComparer.Ordinal);
        foreach (TypeDefinitionHandle handle in metadata.TypeDefinitions)
        {
            TypeDefinition type = metadata.GetTypeDefinition(handle);
            if (!IsPubliclyVisible(metadata, handle) || IsCompilerGeneratedType(metadata, handle))
            {
                continue;
            }

            AddType(metadata, provider, handle, type, members);
        }

        return members;
    }

    private static bool IsCompilerGeneratedType(MetadataReader metadata, TypeDefinitionHandle handle)
    {
        TypeDefinitionHandle current = handle;
        while (!current.IsNil)
        {
            TypeDefinition type = metadata.GetTypeDefinition(current);
            if (metadata.GetString(type.Name) is ['<', ..])
            {
                return true;
            }

            current = type.GetDeclaringType();
        }

        return false;
    }

    private static bool IsPubliclyVisible(MetadataReader metadata, TypeDefinitionHandle handle)
    {
        TypeDefinitionHandle current = handle;
        while (!current.IsNil)
        {
            TypeDefinition type = metadata.GetTypeDefinition(current);
            TypeDefinitionHandle declaring = type.GetDeclaringType();
            TypeAttributes visibility = type.Attributes & TypeAttributes.VisibilityMask;
            if (declaring.IsNil)
            {
                return visibility is TypeAttributes.Public;
            }

            if (visibility is not TypeAttributes.NestedPublic)
            {
                return false;
            }

            current = declaring;
        }

        return false;
    }

    private static void AddType(
        MetadataReader metadata,
        ApiTypeProvider provider,
        TypeDefinitionHandle handle,
        TypeDefinition type,
        Dictionary<string, PublicApiMember> members)
    {
        string documentationName = provider.DocumentationName(handle);
        string[] typeParameters = GenericParameterNames(metadata, type.GetGenericParameters());
        string displayName = DisplayTypeName(metadata.GetString(type.Name), typeParameters);
        byte nullableContext = NullableContext(metadata, type);
        members.Add(
            "T:" + documentationName,
            new PublicApiMember(
                displayName,
                displayName,
                TypeParameters: OwnTypeParameters(metadata, type, typeParameters)));

        AddMethods(
            metadata,
            provider,
            type,
            documentationName,
            displayName,
            typeParameters,
            nullableContext,
            members);
        AddProperties(
            metadata,
            provider,
            type,
            documentationName,
            typeParameters,
            displayName,
            nullableContext,
            members);
        AddFields(metadata, provider, type, documentationName, typeParameters, displayName, members);
        AddEvents(metadata, provider, type, documentationName, typeParameters, displayName, members);
    }

    [SuppressMessage("Correctness", "IDISP001:Dispose created", Justification = "The builder is disposed in a finally block; a using declaration cannot be passed by ref to the append helpers.")]
    private static void AddMethods(
        MetadataReader metadata,
        ApiTypeProvider provider,
        TypeDefinition type,
        string documentationType,
        string displayType,
        string[] typeParameters,
        byte nullableContext,
        Dictionary<string, PublicApiMember> members)
    {
        Span<char> idBuffer = stackalloc char[256];
        Span<char> displayBuffer = stackalloc char[256];
        foreach (MethodDefinitionHandle handle in type.GetMethods())
        {
            MethodDefinition method = metadata.GetMethodDefinition(handle);
            string metadataName = metadata.GetString(method.Name);
            if (!IsPublic(method.Attributes)
                || IsAccessor(metadataName)
                || HasCompilerGeneratedAttribute(metadata, method.GetCustomAttributes()))
            {
                continue;
            }

            string[] methodParameters = GenericParameterNames(metadata, method.GetGenericParameters());
            GenericContext context = new(typeParameters, methodParameters);
            MethodSignature<ApiType> signature = method.DecodeSignature(provider, context);
            string identity = MethodIdentity(idBuffer, documentationType, metadataName, methodParameters.Length, signature);
            PooledTextBuilder display = new(displayBuffer);
            try
            {
                AppendMethodDisplay(
                    ref display,
                    metadata,
                    method,
                    metadataName,
                    displayType,
                    methodParameters,
                    signature,
                    nullableContext);
                members.Add(
                    identity,
                    new PublicApiMember(
                        displayType,
                        display.ToString(),
                        ParameterNames(metadata, method.GetParameters(), signature.ParameterTypes.Length),
                        methodParameters,
                        ReturnsValue: metadataName is not (".ctor" or ".cctor")
                            && !string.Equals(signature.ReturnType.Documentation, "System.Void", StringComparison.Ordinal)));
            }
            finally
            {
                display.Dispose();
            }
        }
    }

    /// <summary>
    /// A nested type's metadata repeats its declaring type's generic parameters ahead of its own; those are
    /// documented on the declaring type, so only the rest are this type's to describe.
    /// </summary>
    /// <param name="metadata">Metadata the type is read from.</param>
    /// <param name="type">Type whose own generic parameters are wanted.</param>
    /// <param name="typeParameters">Every generic parameter the type's metadata lists.</param>
    private static string[] OwnTypeParameters(MetadataReader metadata, TypeDefinition type, string[] typeParameters)
    {
        TypeDefinitionHandle declaring = type.GetDeclaringType();
        int inherited = declaring.IsNil ? 0 : metadata.GetTypeDefinition(declaring).GetGenericParameters().Count;
        return inherited is 0 ? typeParameters : typeParameters[inherited..];
    }

    private static string[] ParameterNames(MetadataReader metadata, ParameterHandleCollection handles, int count)
    {
        if (count is 0)
        {
            return [];
        }

        string[] names = new string[count];
        int found = 0;
        foreach (ParameterHandle handle in handles)
        {
            Parameter parameter = metadata.GetParameter(handle);
            if (parameter.SequenceNumber is > 0 && parameter.SequenceNumber <= count && !parameter.Name.IsNil)
            {
                names[found++] = metadata.GetString(parameter.Name);
            }
        }

        return found == count ? names : names[..found];
    }

    [SuppressMessage("Correctness", "IDISP001:Dispose created", Justification = "The builder is disposed in a finally block; a using declaration cannot be passed by ref to the append helpers.")]
    private static string MethodIdentity(
        Span<char> buffer,
        string documentationType,
        string metadataName,
        int genericArity,
        MethodSignature<ApiType> signature)
    {
        PooledTextBuilder id = new(buffer);
        try
        {
            id.Append("M:");
            id.Append(documentationType);
            id.Append('.');
            id.Append(metadataName switch
            {
                ".ctor" => "#ctor",
                ".cctor" => "#cctor",
                _ => metadataName,
            });
            if (genericArity is not 0)
            {
                id.Append("``");
                id.Append(genericArity);
            }

            AppendDocumentationParameters(ref id, signature.ParameterTypes);
            if (string.Equals(metadataName, "op_Implicit", StringComparison.Ordinal)
                || string.Equals(metadataName, "op_Explicit", StringComparison.Ordinal))
            {
                id.Append('~');
                id.Append(signature.ReturnType.Documentation);
            }

            return id.ToString();
        }
        finally
        {
            id.Dispose();
        }
    }

    [SuppressMessage("Correctness", "IDISP001:Dispose created", Justification = "The builder is disposed in a finally block; a using declaration cannot be passed by ref to the append helpers.")]
    private static void AddProperties(
        MetadataReader metadata,
        ApiTypeProvider provider,
        TypeDefinition type,
        string documentationType,
        string[] typeParameters,
        string displayType,
        byte nullableContext,
        Dictionary<string, PublicApiMember> members)
    {
        GenericContext context = new(typeParameters, []);
        Span<char> idBuffer = stackalloc char[256];
        Span<char> displayBuffer = stackalloc char[128];
        foreach (PropertyDefinitionHandle handle in type.GetProperties())
        {
            PropertyDefinition property = metadata.GetPropertyDefinition(handle);
            PropertyAccessors accessors = property.GetAccessors();
            if (!IsPublic(metadata, accessors.Getter) && !IsPublic(metadata, accessors.Setter))
            {
                continue;
            }

            MethodSignature<ApiType> signature = property.DecodeSignature(provider, context);
            byte nullability = NullableAnnotation(metadata, property.GetCustomAttributes())
                ?? PropertyReturnNullability(metadata, accessors, nullableContext);
            ApiType propertyType = ApplyNullability(signature.ReturnType, nullability);
            string name = metadata.GetString(property.Name);
            string identity = PropertyIdentity(idBuffer, documentationType, name, signature.ParameterTypes);
            PooledTextBuilder display = new(displayBuffer);
            try
            {
                display.Append(propertyType.Display);
                display.Append(' ');
                if (signature.ParameterTypes.IsEmpty)
                {
                    display.Append(name);
                }
                else
                {
                    display.Append("this[");
                    AppendDisplayTypes(ref display, signature.ParameterTypes);
                    display.Append(']');
                }

                MethodDefinitionHandle accessor = accessors.Getter.IsNil ? accessors.Setter : accessors.Getter;
                members.Add(
                    identity,
                    new PublicApiMember(
                        displayType,
                        display.ToString(),
                        ParameterNames(
                            metadata,
                            metadata.GetMethodDefinition(accessor).GetParameters(),
                            signature.ParameterTypes.Length)));
            }
            finally
            {
                display.Dispose();
            }
        }
    }

    [SuppressMessage("Correctness", "IDISP001:Dispose created", Justification = "The builder is disposed in a finally block; a using declaration cannot be passed by ref to the append helpers.")]
    private static string PropertyIdentity(
        Span<char> buffer,
        string documentationType,
        string name,
        ImmutableArray<ApiType> parameters)
    {
        PooledTextBuilder id = new(buffer);
        try
        {
            id.Append("P:");
            id.Append(documentationType);
            id.Append('.');
            id.Append(name);
            AppendDocumentationParameters(ref id, parameters);
            return id.ToString();
        }
        finally
        {
            id.Dispose();
        }
    }

    private static void AddFields(
        MetadataReader metadata,
        ApiTypeProvider provider,
        TypeDefinition type,
        string documentationType,
        string[] typeParameters,
        string displayType,
        Dictionary<string, PublicApiMember> members)
    {
        GenericContext context = new(typeParameters, []);
        foreach (FieldDefinitionHandle handle in type.GetFields())
        {
            FieldDefinition field = metadata.GetFieldDefinition(handle);
            if ((field.Attributes & FieldAttributes.FieldAccessMask) is not FieldAttributes.Public)
            {
                continue;
            }

            string name = metadata.GetString(field.Name);
            if (string.Equals(name, "value__", StringComparison.Ordinal))
            {
                continue;
            }

            ApiType fieldType = field.DecodeSignature(provider, context);
            members.Add(
                "F:" + documentationType + "." + name,
                new PublicApiMember(displayType, fieldType.Display + " " + name));
        }
    }

    private static void AddEvents(
        MetadataReader metadata,
        ApiTypeProvider provider,
        TypeDefinition type,
        string documentationType,
        string[] typeParameters,
        string displayType,
        Dictionary<string, PublicApiMember> members)
    {
        GenericContext context = new(typeParameters, []);
        foreach (EventDefinitionHandle handle in type.GetEvents())
        {
            EventDefinition @event = metadata.GetEventDefinition(handle);
            EventAccessors accessors = @event.GetAccessors();
            if (!IsPublic(metadata, accessors.Adder) && !IsPublic(metadata, accessors.Remover))
            {
                continue;
            }

            string name = metadata.GetString(@event.Name);
            ApiType eventType = provider.GetTypeFromHandle(metadata, @event.Type, context);
            members.Add(
                "E:" + documentationType + "." + name,
                new PublicApiMember(displayType, "event " + eventType.Display + " " + name));
        }
    }

    private static void AppendMethodDisplay(
        ref PooledTextBuilder builder,
        MetadataReader metadata,
        MethodDefinition method,
        string metadataName,
        string displayType,
        string[] genericParameters,
        MethodSignature<ApiType> signature,
        byte declaringNullableContext)
    {
        byte nullableContext = NullableContext(metadata, method, declaringNullableContext);
        ApiType returnType = ApplyNullability(
            signature.ReturnType,
            ReturnNullability(metadata, method, nullableContext));
        string name = metadataName switch
        {
            ".ctor" => displayType,
            ".cctor" => displayType,
            "op_Implicit" => "implicit operator " + returnType.Display,
            "op_Explicit" => "explicit operator " + returnType.Display,
            _ => metadataName,
        };
        if (metadataName is not (".ctor" or ".cctor" or "op_Implicit" or "op_Explicit"))
        {
            builder.Append(returnType.Display);
            builder.Append(' ');
        }

        builder.Append(name);
        AppendGenericParameters(ref builder, genericParameters);
        builder.Append('(');
        AppendDisplayParameters(
            ref builder,
            metadata,
            signature.ParameterTypes,
            method.GetParameters(),
            nullableContext);
        builder.Append(')');
    }

    private static void AppendDocumentationParameters(
        ref PooledTextBuilder builder,
        ImmutableArray<ApiType> parameters)
    {
        if (parameters.IsEmpty)
        {
            return;
        }

        builder.Append('(');
        for (int index = 0; index < parameters.Length; index++)
        {
            if (index is not 0)
            {
                builder.Append(',');
            }

            builder.Append(parameters[index].Documentation);
        }

        builder.Append(')');
    }

    [SuppressMessage("Style", "IDE0072:Add missing cases to switch expression", Justification = "The default arm deliberately covers every other value of a large framework enum; listing those values would add arms with no behaviour.")]
    private static void AppendDisplayParameters(
        ref PooledTextBuilder builder,
        MetadataReader metadata,
        ImmutableArray<ApiType> parameters,
        ParameterHandleCollection handles,
        byte nullableContext)
    {
        ParameterHandleCollection.Enumerator enumerator = handles.GetEnumerator();
        bool hasParameter = enumerator.MoveNext();
        for (int index = 0; index < parameters.Length; index++)
        {
            if (index is not 0)
            {
                builder.Append(", ");
            }

            Parameter definition = default;
            while (hasParameter)
            {
                definition = metadata.GetParameter(enumerator.Current);
                if (definition.SequenceNumber >= index + 1)
                {
                    break;
                }

                hasParameter = enumerator.MoveNext();
            }

            ApiType parameterType = ApplyNullability(
                parameters[index],
                definition.Name.IsNil
                    ? nullableContext
                    : NullableAnnotation(metadata, definition.GetCustomAttributes()) ?? nullableContext);
            string display = parameterType.Display;
            if (display.StartsWith("ref ", StringComparison.Ordinal))
            {
                string modifier = definition.Attributes switch
                {
                    var attributes when attributes.HasFlag(ParameterAttributes.Out) => "out ",
                    var attributes when attributes.HasFlag(ParameterAttributes.In) => "in ",
                    _ => "ref ",
                };
                builder.Append(modifier);
                builder.Append(display.AsSpan(4));
            }
            else
            {
                builder.Append(display);
            }

            if (!definition.Name.IsNil)
            {
                builder.Append(' ');
                builder.Append(metadata.GetString(definition.Name));
            }

            hasParameter = hasParameter && enumerator.MoveNext();
        }
    }

    private static byte NullableContext(
        MetadataReader metadata,
        MethodDefinition method,
        byte declaringContext)
    {
        byte? methodContext = NullableAnnotation(
            metadata,
            method.GetCustomAttributes(),
            "NullableContextAttribute");
        return methodContext is not null ? methodContext.GetValueOrDefault() : declaringContext;
    }

    private static byte NullableContext(MetadataReader metadata, TypeDefinition type) =>
        NullableAnnotation(
            metadata,
            type.GetCustomAttributes(),
            "NullableContextAttribute") ?? 0;

    private static byte PropertyReturnNullability(
        MetadataReader metadata,
        PropertyAccessors accessors,
        byte nullableContext) =>
        accessors.Getter.IsNil
            ? nullableContext
            : ReturnNullability(
                metadata,
                metadata.GetMethodDefinition(accessors.Getter),
                nullableContext);

    private static byte ReturnNullability(
        MetadataReader metadata,
        MethodDefinition method,
        byte nullableContext)
    {
        foreach (ParameterHandle handle in method.GetParameters())
        {
            Parameter parameter = metadata.GetParameter(handle);
            if (parameter.SequenceNumber is 0)
            {
                return NullableAnnotation(metadata, parameter.GetCustomAttributes()) ?? nullableContext;
            }
        }

        return nullableContext;
    }

    private static ApiType ApplyNullability(ApiType type, byte annotation) =>
        annotation is 2 && type.IsNullableCapable
            ? type with { Display = type.Display + "?" }
            : type;

    private static byte? NullableAnnotation(
        MetadataReader metadata,
        CustomAttributeHandleCollection attributes,
        string attributeName = "NullableAttribute")
    {
        foreach (CustomAttributeHandle handle in attributes)
        {
            CustomAttribute attribute = metadata.GetCustomAttribute(handle);
            if (!IsAttribute(metadata, attribute, attributeName, "System.Runtime.CompilerServices"))
            {
                continue;
            }

            BlobReader value = metadata.GetBlobReader(attribute.Value);
            if (value.RemainingBytes < 3 || value.ReadUInt16() is not 1)
            {
                return null;
            }

            if (value.RemainingBytes is 3)
            {
                return value.ReadByte();
            }

            int count = value.ReadInt32();
            return count > 0 && value.RemainingBytes >= count + 2
                ? value.ReadByte()
                : null;
        }

        return null;
    }

    [SuppressMessage("Style", "IDE0072:Add missing cases to switch expression", Justification = "The default arm deliberately covers every other value of a large framework enum; listing those values would add arms with no behaviour.")]
    private static bool IsAttribute(
        MetadataReader metadata,
        CustomAttribute attribute,
        string name,
        string @namespace)
    {
        EntityHandle type = attribute.Constructor.Kind switch
        {
            HandleKind.MemberReference => metadata.GetMemberReference(
                (MemberReferenceHandle)attribute.Constructor).Parent,
            HandleKind.MethodDefinition => metadata.GetMethodDefinition(
                (MethodDefinitionHandle)attribute.Constructor).GetDeclaringType(),
            _ => default,
        };

        return type.Kind switch
        {
            HandleKind.TypeReference => IsAttribute(
                metadata,
                metadata.GetTypeReference((TypeReferenceHandle)type),
                name,
                @namespace),
            HandleKind.TypeDefinition => IsAttribute(
                metadata,
                metadata.GetTypeDefinition((TypeDefinitionHandle)type),
                name,
                @namespace),
            _ => false,
        };
    }

    private static bool IsAttribute(
        MetadataReader metadata,
        TypeReference type,
        string name,
        string @namespace) =>
        metadata.StringComparer.Equals(type.Name, name)
        && metadata.StringComparer.Equals(type.Namespace, @namespace);

    private static bool IsAttribute(
        MetadataReader metadata,
        TypeDefinition type,
        string name,
        string @namespace) =>
        metadata.StringComparer.Equals(type.Name, name)
        && metadata.StringComparer.Equals(type.Namespace, @namespace);

    private static void AppendDisplayTypes(ref PooledTextBuilder builder, ImmutableArray<ApiType> parameters)
    {
        for (int index = 0; index < parameters.Length; index++)
        {
            if (index is not 0)
            {
                builder.Append(", ");
            }

            builder.Append(parameters[index].Display);
        }
    }

    private static void AppendGenericParameters(ref PooledTextBuilder builder, string[] parameters)
    {
        if (parameters.Length is 0)
        {
            return;
        }

        builder.Append('<');
        builder.Append(parameters[0]);
        for (int index = 1; index < parameters.Length; index++)
        {
            builder.Append(", ");
            builder.Append(parameters[index]);
        }

        builder.Append('>');
    }

    private static string[] GenericParameterNames(
        MetadataReader metadata,
        GenericParameterHandleCollection handles)
    {
        if (handles.Count is 0)
        {
            return [];
        }

        string[] names = new string[handles.Count];
        foreach (GenericParameterHandle handle in handles)
        {
            GenericParameter parameter = metadata.GetGenericParameter(handle);
            names[parameter.Index] = metadata.GetString(parameter.Name);
        }

        return names;
    }

    [SuppressMessage("Correctness", "IDISP001:Dispose created", Justification = "The builder is disposed in a finally block; a using declaration cannot be passed by ref to the append helpers.")]
    private static string DisplayTypeName(string metadataName, string[] parameters)
    {
        int arity = metadataName.IndexOf('`', StringComparison.Ordinal);
        string name = arity < 0 ? metadataName : metadataName[..arity];
        if (parameters.Length is 0)
        {
            return name;
        }

        Span<char> initial = stackalloc char[128];
        PooledTextBuilder builder = new(initial);
        try
        {
            builder.Append(name);
            AppendGenericParameters(ref builder, parameters);
            return builder.ToString();
        }
        finally
        {
            builder.Dispose();
        }
    }

    private static bool IsPublic(MetadataReader metadata, MethodDefinitionHandle handle) =>
        !handle.IsNil && IsPublic(metadata.GetMethodDefinition(handle).Attributes);

    private static bool IsPublic(MethodAttributes attributes) =>
        (attributes & MethodAttributes.MemberAccessMask) is MethodAttributes.Public;

    private static bool IsAccessor(string name) => name is
        ['g', 'e', 't', '_', ..]
        or ['s', 'e', 't', '_', ..]
        or ['a', 'd', 'd', '_', ..]
        or ['r', 'e', 'm', 'o', 'v', 'e', '_', ..];

    [SuppressMessage("Style", "IDE0072:Add missing cases to switch expression", Justification = "The default arm deliberately covers every other value of a large framework enum; listing those values would add arms with no behaviour.")]
    private static bool HasCompilerGeneratedAttribute(
        MetadataReader metadata,
        CustomAttributeHandleCollection attributes)
    {
        foreach (CustomAttributeHandle handle in attributes)
        {
            CustomAttribute attribute = metadata.GetCustomAttribute(handle);
            EntityHandle type = attribute.Constructor.Kind switch
            {
                HandleKind.MemberReference => metadata.GetMemberReference(
                    (MemberReferenceHandle)attribute.Constructor).Parent,
                HandleKind.MethodDefinition => metadata.GetMethodDefinition(
                    (MethodDefinitionHandle)attribute.Constructor).GetDeclaringType(),
                _ => default,
            };

            bool compilerGenerated = type.Kind switch
            {
                HandleKind.TypeReference => IsCompilerGeneratedAttribute(
                    metadata,
                    metadata.GetTypeReference((TypeReferenceHandle)type)),
                HandleKind.TypeDefinition => IsCompilerGeneratedAttribute(
                    metadata,
                    metadata.GetTypeDefinition((TypeDefinitionHandle)type)),
                _ => false,
            };
            if (compilerGenerated)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsCompilerGeneratedAttribute(MetadataReader metadata, TypeReference type) =>
        metadata.StringComparer.Equals(type.Name, "CompilerGeneratedAttribute")
        && metadata.StringComparer.Equals(type.Namespace, "System.Runtime.CompilerServices");

    private static bool IsCompilerGeneratedAttribute(MetadataReader metadata, TypeDefinition type) =>
        metadata.StringComparer.Equals(type.Name, "CompilerGeneratedAttribute")
        && metadata.StringComparer.Equals(type.Namespace, "System.Runtime.CompilerServices");
}
