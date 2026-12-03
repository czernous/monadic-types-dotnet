using System.Collections.Immutable;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace MonadicTypes.Architecture.Tests.CompiledCode;

/// <summary>
/// Reads compiled assemblies through metadata, without loading them, and reports constructs the source rules
/// forbid but a source-level ban cannot see.
/// </summary>
internal static class CompiledCodeScanner
{
    /// <summary>
    /// Member lookups and invocations that defeat trimming and NativeAOT. BannedSymbols.txt bans reflection
    /// *types*, and these are members of types it cannot ban (Type, Delegate, RuntimeHelpers), so a call such as
    /// typeof(T).GetMethod(...) compiles cleanly in a shipping project unless the trim analyzer happens to flag
    /// its particular overload.
    /// </summary>
    private static readonly ImmutableHashSet<string> ReflectionMembers = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "System.Type.GetMethod",
        "System.Type.GetMethods",
        "System.Type.GetProperty",
        "System.Type.GetProperties",
        "System.Type.GetField",
        "System.Type.GetFields",
        "System.Type.GetMember",
        "System.Type.GetMembers",
        "System.Type.GetConstructor",
        "System.Type.GetConstructors",
        "System.Type.GetEvent",
        "System.Type.GetEvents",
        "System.Type.InvokeMember",
        "System.Type.MakeGenericType",
        "System.Type.GetType",
        "System.Reflection.MethodBase.Invoke",
        "System.Reflection.MethodInfo.MakeGenericMethod",
        "System.Delegate.DynamicInvoke",
        "System.Activator.CreateInstance",
        "System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject");

    /// <summary>
    /// Heap-allocated closures: compiler-generated display classes. A display <i>struct</i> (captured by a
    /// local function and passed by reference) does not allocate and is not reported.
    /// </summary>
    /// <param name="assemblyPath">Path of the compiled assembly to scan.</param>
    /// <returns>One finding per heap-allocated closure, naming its type and captured fields.</returns>
    public static ImmutableArray<string> FindHeapClosures(string assemblyPath)
    {
        using FileStream stream = File.OpenRead(assemblyPath);
        using PEReader pe = new(stream);
        MetadataReader metadata = pe.GetMetadataReader();
        ImmutableArray<string>.Builder findings = ImmutableArray.CreateBuilder<string>();
        foreach (TypeDefinitionHandle handle in metadata.TypeDefinitions)
        {
            TypeDefinition type = metadata.GetTypeDefinition(handle);
            string name = metadata.GetString(type.Name);
            if (!name.StartsWith("<>c__DisplayClass", StringComparison.Ordinal) || IsValueType(metadata, type))
            {
                continue;
            }

            string captured = string.Join(", ", type.GetFields()
                .Select(field => metadata.GetString(metadata.GetFieldDefinition(field).Name)));
            findings.Add($"{FullName(metadata, type)} captures [{captured}]");
        }

        return findings.ToImmutable();
    }

    /// <summary>Calls to the reflection members in <see cref="ReflectionMembers"/>.</summary>
    /// <param name="assemblyPath">Path of the compiled assembly to scan.</param>
    /// <returns>The forbidden reflection members the assembly references.</returns>
    public static ImmutableArray<string> FindReflectionCalls(string assemblyPath)
    {
        using FileStream stream = File.OpenRead(assemblyPath);
        using PEReader pe = new(stream);
        MetadataReader metadata = pe.GetMetadataReader();
        ImmutableArray<string>.Builder findings = ImmutableArray.CreateBuilder<string>();
        foreach (MemberReferenceHandle handle in metadata.MemberReferences)
        {
            MemberReference member = metadata.GetMemberReference(handle);
            if (member.Parent.Kind is not HandleKind.TypeReference)
            {
                continue;
            }

            TypeReference parent = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
            string qualified =
                $"{metadata.GetString(parent.Namespace)}.{metadata.GetString(parent.Name)}.{metadata.GetString(member.Name)}";
            if (ReflectionMembers.Contains(qualified))
            {
                findings.Add(qualified);
            }
        }

        return [.. findings.Distinct(StringComparer.Ordinal)];
    }

    private static bool IsValueType(MetadataReader metadata, TypeDefinition type) =>
        type.BaseType.Kind is HandleKind.TypeReference
        && metadata.GetTypeReference((TypeReferenceHandle)type.BaseType) is var baseType
        && metadata.StringComparer.Equals(baseType.Namespace, "System")
        && metadata.StringComparer.Equals(baseType.Name, "ValueType");

    private static string FullName(MetadataReader metadata, TypeDefinition type)
    {
        string name = metadata.GetString(type.Name);
        TypeDefinitionHandle declaring = type.GetDeclaringType();
        return declaring.IsNil
            ? $"{metadata.GetString(type.Namespace)}.{name}"
            : $"{FullName(metadata, metadata.GetTypeDefinition(declaring))}+{name}";
    }
}
