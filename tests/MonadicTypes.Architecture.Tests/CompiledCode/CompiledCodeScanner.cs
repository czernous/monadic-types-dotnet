using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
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

    /// <summary>
    /// Every call, delegate creation and object creation in the assembly's method bodies, as
    /// <c>Assembly Caller -&gt; Target</c>. The rules below filter this list, and their tests assert it is not
    /// empty, so a scan that read nothing cannot report a clean assembly.
    /// </summary>
    public static ImmutableArray<string> ReadCallSites(string assemblyPath) =>
        [.. ReadSites(assemblyPath).Select(static site => site.Describe()).Distinct(StringComparer.Ordinal)];

    /// <summary>
    /// Delegates created over a lambda or local function compiled as an instance method of the declaring type,
    /// which is how the compiler captures <c>this</c> alone: no display class is emitted, so the closure rule
    /// cannot see it, yet every call allocates the delegate. Reported as <c>Assembly Caller</c>.
    /// </summary>
    public static ImmutableArray<string> FindThisCapturingLambdas(string assemblyPath) =>
        [.. ReadSites(assemblyPath)
            .Where(static site => site.LoadsInstanceLambda)
            .Select(static site => $"{site.Assembly} {site.Caller}")
            .Distinct(StringComparer.Ordinal)];

    /// <summary>
    /// Synchronous waits on a task or value task, as <c>Assembly Caller -&gt; Target</c>. An awaiter's
    /// <c>GetResult</c> inside a compiler-generated async state machine is the compiled form of <c>await</c>
    /// and is not reported; the same call in any other method is.
    /// </summary>
    public static ImmutableArray<string> FindBlockingWaits(string assemblyPath) =>
        [.. ReadSites(assemblyPath)
            .Where(static site => BlockingMembers.Contains(site.Target)
                || (AwaiterResults.Contains(site.Target) && !site.InAsyncStateMachine))
            .Select(static site => site.Describe())
            .Distinct(StringComparer.Ordinal)];

    /// <summary>Calls into a <c>System.Linq</c> type, as <c>Assembly Caller -&gt; Target</c>.</summary>
    public static ImmutableArray<string> FindLinqCalls(string assemblyPath) =>
        [.. ReadSites(assemblyPath)
            .Where(static site => site.Target.StartsWith("System.Linq.", StringComparison.Ordinal))
            .Select(static site => site.Describe())
            .Distinct(StringComparer.Ordinal)];

    // Members that block the calling thread until a task finishes, or read a result that does.
    private static readonly ImmutableHashSet<string> BlockingMembers = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "System.Threading.Tasks.Task.Wait",
        "System.Threading.Tasks.Task.WaitAll",
        "System.Threading.Tasks.Task.WaitAny",
        "System.Threading.Tasks.Task`1.get_Result",
        "System.Threading.Tasks.ValueTask`1.get_Result");

    // Awaiter reads: blocking when written by hand, the compiled form of await inside a state machine.
    private static readonly ImmutableHashSet<string> AwaiterResults = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "System.Runtime.CompilerServices.TaskAwaiter.GetResult",
        "System.Runtime.CompilerServices.TaskAwaiter`1.GetResult",
        "System.Runtime.CompilerServices.ValueTaskAwaiter.GetResult",
        "System.Runtime.CompilerServices.ValueTaskAwaiter`1.GetResult",
        "System.Runtime.CompilerServices.ConfiguredTaskAwaitable+ConfiguredTaskAwaiter.GetResult",
        "System.Runtime.CompilerServices.ConfiguredTaskAwaitable`1+ConfiguredTaskAwaiter.GetResult",
        "System.Runtime.CompilerServices.ConfiguredValueTaskAwaitable+ConfiguredValueTaskAwaiter.GetResult",
        "System.Runtime.CompilerServices.ConfiguredValueTaskAwaitable`1+ConfiguredValueTaskAwaiter.GetResult");

    private static List<CallSite> ReadSites(string assemblyPath)
    {
        using FileStream stream = File.OpenRead(assemblyPath);
        using PEReader pe = new(stream);
        MetadataReader metadata = pe.GetMetadataReader();
        string assembly = metadata.GetString(metadata.GetAssemblyDefinition().Name);
        List<CallSite> sites = [];
        foreach (MethodDefinitionHandle handle in metadata.MethodDefinitions)
        {
            MethodDefinition method = metadata.GetMethodDefinition(handle);
            if (method.RelativeVirtualAddress is 0)
            {
                continue;
            }

            string caller = CallerName(metadata, method);
            bool inStateMachine = IsAsyncStateMachine(metadata, metadata.GetTypeDefinition(method.GetDeclaringType()));
            BlobReader il = pe.GetMethodBody(method.RelativeVirtualAddress).GetILReader();
            while (il.RemainingBytes > 0)
            {
                ILOpCode opCode = ReadOpCode(ref il);
                if (opCode is ILOpCode.Call or ILOpCode.Callvirt or ILOpCode.Newobj or ILOpCode.Ldftn or ILOpCode.Ldvirtftn)
                {
                    EntityHandle target = MetadataTokens.EntityHandle(il.ReadInt32());
                    sites.Add(new CallSite(
                        assembly,
                        caller,
                        TargetName(metadata, target),
                        inStateMachine,
                        opCode is ILOpCode.Ldftn && IsInstanceLambda(metadata, target)));
                }
                else
                {
                    SkipOperand(ref il, opCode);
                }
            }
        }

        return sites;
    }

    private static ILOpCode ReadOpCode(ref BlobReader il)
    {
        byte first = il.ReadByte();
        return first is 0xFE ? (ILOpCode)(0xFE00 | il.ReadByte()) : (ILOpCode)first;
    }

    private static void SkipOperand(ref BlobReader il, ILOpCode opCode)
    {
        if (opCode is ILOpCode.Switch)
        {
            il.Offset += 4 * il.ReadInt32();
            return;
        }

        il.Offset += opCode switch
        {
            _ when opCode.IsBranch() => opCode.GetBranchOperandSize(),
            ILOpCode.Ldarg_s or ILOpCode.Ldarga_s or ILOpCode.Starg_s or ILOpCode.Ldloc_s or ILOpCode.Ldloca_s
                or ILOpCode.Stloc_s or ILOpCode.Ldc_i4_s or ILOpCode.Unaligned => 1,
            ILOpCode.Ldarg or ILOpCode.Ldarga or ILOpCode.Starg or ILOpCode.Ldloc or ILOpCode.Ldloca
                or ILOpCode.Stloc => 2,
            ILOpCode.Ldc_i8 or ILOpCode.Ldc_r8 => 8,
            ILOpCode.Ldc_i4 or ILOpCode.Ldc_r4 or ILOpCode.Jmp or ILOpCode.Calli or ILOpCode.Cpobj
                or ILOpCode.Ldobj or ILOpCode.Ldstr or ILOpCode.Castclass or ILOpCode.Isinst or ILOpCode.Unbox
                or ILOpCode.Ldfld or ILOpCode.Ldflda or ILOpCode.Stfld or ILOpCode.Ldsfld or ILOpCode.Ldsflda
                or ILOpCode.Stsfld or ILOpCode.Stobj or ILOpCode.Box or ILOpCode.Newarr or ILOpCode.Ldelema
                or ILOpCode.Ldelem or ILOpCode.Stelem or ILOpCode.Unbox_any or ILOpCode.Refanyval
                or ILOpCode.Mkrefany or ILOpCode.Ldtoken or ILOpCode.Initobj or ILOpCode.Constrained
                or ILOpCode.Sizeof => 4,
            _ => 0,
        };
    }

    // A lambda or local function the compiler emitted as an instance method of the authored type, rather than
    // as a static-cached method of "<>c" or a member of a display class, captures this and nothing else.
    private static bool IsInstanceLambda(MetadataReader metadata, EntityHandle target)
    {
        if (target.Kind is not HandleKind.MethodDefinition)
        {
            return false;
        }

        MethodDefinition method = metadata.GetMethodDefinition((MethodDefinitionHandle)target);
        string name = metadata.GetString(method.Name);
        TypeDefinition type = metadata.GetTypeDefinition(method.GetDeclaringType());
        return !method.Attributes.HasFlag(MethodAttributes.Static)
            && (name.Contains(">b__", StringComparison.Ordinal) || name.Contains(">g__", StringComparison.Ordinal))
            && !metadata.GetString(type.Name).StartsWith('<');
    }

    private static bool IsAsyncStateMachine(MetadataReader metadata, TypeDefinition type)
    {
        foreach (InterfaceImplementationHandle handle in type.GetInterfaceImplementations())
        {
            EntityHandle contract = metadata.GetInterfaceImplementation(handle).Interface;
            if (contract.Kind is HandleKind.TypeReference
                && metadata.StringComparer.Equals(
                    metadata.GetTypeReference((TypeReferenceHandle)contract).Name,
                    "IAsyncStateMachine"))
            {
                return true;
            }
        }

        return false;
    }

    // Names a call site by the authored member it came from: a lambda "<Map>b__3_0", a local function
    // "<Map>g__Local|3_0" and a state machine "<MapAsync>d__4.MoveNext" are reported as Map and MapAsync on the
    // authored type, so an allowlist entry survives the compiler renumbering its generated members.
    private static string CallerName(MetadataReader metadata, MethodDefinition method)
    {
        string name = metadata.GetString(method.Name);
        TypeDefinition type = metadata.GetTypeDefinition(method.GetDeclaringType());
        string typeName = metadata.GetString(type.Name);
        string member = name.StartsWith('<') ? Authored(name) : typeName.StartsWith('<') ? Authored(typeName) : name;
        // Top-level generated types (<Module>, <PrivateImplementationDetails>) have no authored owner.
        while (typeName.StartsWith('<') && !type.GetDeclaringType().IsNil)
        {
            type = metadata.GetTypeDefinition(type.GetDeclaringType());
            typeName = metadata.GetString(type.Name);
        }

        return $"{ShortName(metadata, type)}.{member}";
    }

    private static string Authored(string generated) => generated[1..generated.IndexOf('>', StringComparison.Ordinal)];

    private static string ShortName(MetadataReader metadata, TypeDefinition type)
    {
        string name = metadata.GetString(type.Name);
        int arity = name.IndexOf('`', StringComparison.Ordinal);
        name = arity < 0 ? name : name[..arity];
        TypeDefinitionHandle declaring = type.GetDeclaringType();
        return declaring.IsNil ? name : $"{ShortName(metadata, metadata.GetTypeDefinition(declaring))}+{name}";
    }

    private static string TargetName(MetadataReader metadata, EntityHandle target) => target.Kind switch
    {
        HandleKind.MethodDefinition => MethodDefinitionName(metadata, (MethodDefinitionHandle)target),
        HandleKind.MemberReference => MemberReferenceName(metadata, (MemberReferenceHandle)target),
        HandleKind.MethodSpecification =>
            TargetName(metadata, metadata.GetMethodSpecification((MethodSpecificationHandle)target).Method),
        _ => string.Empty,
    };

    private static string MethodDefinitionName(MetadataReader metadata, MethodDefinitionHandle handle)
    {
        MethodDefinition method = metadata.GetMethodDefinition(handle);
        return $"{FullName(metadata, metadata.GetTypeDefinition(method.GetDeclaringType()))}.{metadata.GetString(method.Name)}";
    }

    private static string MemberReferenceName(MetadataReader metadata, MemberReferenceHandle handle)
    {
        MemberReference member = metadata.GetMemberReference(handle);
        return $"{TypeName(metadata, member.Parent)}.{metadata.GetString(member.Name)}";
    }

    // A member of a generic instantiation (Task<int>.get_Result) hangs off a TypeSpecification, so the
    // signature is decoded down to its generic type definition; without this every generic target is unnamed.
    private static string TypeName(MetadataReader metadata, EntityHandle type)
    {
        switch (type.Kind)
        {
            case HandleKind.TypeDefinition:
                return FullName(metadata, metadata.GetTypeDefinition((TypeDefinitionHandle)type));
            case HandleKind.TypeReference:
                TypeReference reference = metadata.GetTypeReference((TypeReferenceHandle)type);
                string name = metadata.GetString(reference.Name);
                string space = metadata.GetString(reference.Namespace);
                return reference.ResolutionScope.Kind is HandleKind.TypeReference
                    ? $"{TypeName(metadata, reference.ResolutionScope)}+{name}"
                    : space.Length is 0 ? name : $"{space}.{name}";
            case HandleKind.TypeSpecification:
                BlobReader signature = metadata.GetBlobReader(
                    metadata.GetTypeSpecification((TypeSpecificationHandle)type).Signature);
                if (signature.ReadSignatureTypeCode() is not SignatureTypeCode.GenericTypeInstance)
                {
                    return string.Empty;
                }

                _ = signature.ReadSignatureTypeCode();
                return TypeName(metadata, signature.ReadTypeHandle());
            default:
                return string.Empty;
        }
    }

    private readonly record struct CallSite(
        string Assembly,
        string Caller,
        string Target,
        bool InAsyncStateMachine,
        bool LoadsInstanceLambda)
    {
        public string Describe() => $"{Assembly} {Caller} -> {Target}";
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
