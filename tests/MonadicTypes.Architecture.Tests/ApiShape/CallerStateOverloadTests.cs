using System.Collections.Immutable;
using System.Globalization;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using MonadicTypes.Architecture.Tests.CompiledCode;

namespace MonadicTypes.Architecture.Tests.ApiShape;

/// <summary>
/// Every public operation that takes a delegate also offers a caller-state overload, so a callback that needs an
/// ambient value can stay <see langword="static"/> instead of allocating a closure on every call
/// (<c language="text">docs/adr/0004-delegate-taking-operations-offer-caller-state-overloads.md</c>).
/// </summary>
/// <remarks>
/// Read from compiled metadata, like the rest of this suite. A caller-state sibling has the same name, a generic
/// parameter named <c language="csharp">TState</c>, and one parameter more than the delegate form. LINQ query
/// operators are exempt by name: query syntax has no way to pass state, so a state overload would never be
/// reached from the syntax they exist for.
/// </remarks>
public sealed class CallerStateOverloadTests
{
    private static readonly ImmutableHashSet<string> QuerySyntaxOperators = ImmutableHashSet.Create(
        StringComparer.Ordinal,
        "MonadicTypes.Linq.QueryExtensions.Select",
        "MonadicTypes.Linq.QueryExtensions.SelectMany",
        "MonadicTypes.Linq.QueryExtensions.Where");

    /// <summary>The runtime assemblies the rule reads.</summary>
    /// <returns>One path per runtime package.</returns>
    public static TheoryData<string> RuntimeAssemblies() => ShippingAssemblyTests.RuntimeAssemblies();

    [Theory]
    [MemberData(nameof(RuntimeAssemblies))]
    public void EveryDelegateOperationHasACallerStateSibling(string assemblyPath)
    {
        ImmutableArray<PublicMethod> methods = PublicMethods(assemblyPath);
        Assert.NotEmpty(methods);

        string[] missing = [.. methods
            .Where(method => method.TakesDelegate
                && !method.IsCallerState
                && !QuerySyntaxOperators.Contains(method.Name)
                && !methods.Any(candidate => candidate.IsSiblingOf(method)))
            .Select(static method => method.Name)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];

        Assert.True(
            missing.Length is 0,
            Path.GetFileName(assemblyPath) + " has delegate-taking operations without a caller-state overload:"
                + Environment.NewLine + string.Join(Environment.NewLine, missing));
    }

    [Fact]
    public void ReportsAPlantedOperationWithoutASibling()
    {
        ImmutableArray<PublicMethod> methods = PlantedMethods();

        Assert.Contains(
            methods,
            method => method.Name.EndsWith(".Observe", StringComparison.Ordinal)
                && !methods.Any(candidate => candidate.IsSiblingOf(method)));
    }

    [Fact]
    public void AcceptsAPlantedOperationWithASibling()
    {
        ImmutableArray<PublicMethod> methods = PlantedMethods();
        PublicMethod transform = Assert.Single(
            methods,
            static method => method.Name.EndsWith(".Transform", StringComparison.Ordinal) && !method.IsCallerState);

        Assert.Contains(methods, candidate => candidate.IsSiblingOf(transform));
    }

    private static ImmutableArray<PublicMethod> PlantedMethods() =>
        [.. PublicMethods(typeof(CallerStateOverloadTests).Assembly.Location, includeNonPublicTypes: true)
            .Where(static method => method.Name.Contains("+" + nameof(PlantedApi) + ".", StringComparison.Ordinal))];

    private static ImmutableArray<PublicMethod> PublicMethods(string assemblyPath, bool includeNonPublicTypes = false)
    {
        using FileStream stream = File.OpenRead(assemblyPath);
        using PEReader reader = new(stream);
        MetadataReader metadata = reader.GetMetadataReader();
        TypeNames names = new(metadata);
        ImmutableArray<PublicMethod>.Builder methods = ImmutableArray.CreateBuilder<PublicMethod>();
        foreach (TypeDefinitionHandle typeHandle in metadata.TypeDefinitions)
        {
            TypeDefinition type = metadata.GetTypeDefinition(typeHandle);
            if ((!includeNonPublicTypes && !IsVisible(metadata, type)) || metadata.GetString(type.Name) is ['<', ..])
            {
                continue;
            }

            string typeName = names.Full(typeHandle);
            foreach (MethodDefinitionHandle methodHandle in type.GetMethods())
            {
                MethodDefinition method = metadata.GetMethodDefinition(methodHandle);
                if ((method.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public
                    || method.Attributes.HasFlag(MethodAttributes.SpecialName))
                {
                    continue;
                }

                MethodSignature<string> signature = method.DecodeSignature(names, genericContext: null);
                methods.Add(new PublicMethod(
                    $"{typeName}.{metadata.GetString(method.Name)}",
                    signature.ParameterTypes.Length,
                    signature.ParameterTypes.Any(IsDelegate),
                    method.GetGenericParameters().Any(handle => metadata.StringComparer.Equals(
                        metadata.GetGenericParameter(handle).Name,
                        "TState"))));
            }
        }

        return methods.ToImmutable();
    }

    private static bool IsDelegate(string parameterType) =>
        parameterType.StartsWith("System.Func`", StringComparison.Ordinal)
        || parameterType.StartsWith("System.Action", StringComparison.Ordinal);

    private static bool IsVisible(MetadataReader metadata, TypeDefinition type)
    {
        TypeAttributes visibility = type.Attributes & TypeAttributes.VisibilityMask;
        return visibility == TypeAttributes.Public
            || (visibility == TypeAttributes.NestedPublic
                && IsVisible(metadata, metadata.GetTypeDefinition(type.GetDeclaringType())));
    }

    /// <summary>One public method, as the rule needs it.</summary>
    /// <param name="Name">The declaring type's full name and the method name.</param>
    /// <param name="Parameters">The number of declared parameters, an extension receiver included.</param>
    /// <param name="TakesDelegate">Whether a parameter is a <c language="csharp">Func</c> or <c language="csharp">Action</c>.</param>
    /// <param name="IsCallerState">Whether the method has a generic parameter named <c language="csharp">TState</c>.</param>
    private sealed record PublicMethod(string Name, int Parameters, bool TakesDelegate, bool IsCallerState)
    {
        /// <summary>Whether this method is the caller-state overload of <paramref name="method"/>.</summary>
        /// <param name="method">The delegate-taking operation.</param>
        /// <returns><see langword="true"/> for a same-named <c language="csharp">TState</c> overload with one more parameter.</returns>
        public bool IsSiblingOf(PublicMethod method) =>
            IsCallerState
            && string.Equals(Name, method.Name, StringComparison.Ordinal)
            && Parameters == method.Parameters + 1;
    }

    /// <summary>Decodes signatures into full type names, which is all the rule compares.</summary>
    /// <param name="metadata">The assembly's metadata.</param>
    private sealed class TypeNames(MetadataReader metadata) : ISignatureTypeProvider<string, object?>
    {
        public string Full(TypeDefinitionHandle handle)
        {
            TypeDefinition type = metadata.GetTypeDefinition(handle);
            string name = metadata.GetString(type.Name);
            TypeDefinitionHandle declaring = type.GetDeclaringType();
            return declaring.IsNil
                ? QualifiedName(metadata.GetString(type.Namespace), name)
                : $"{Full(declaring)}+{name}";
        }

        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => Full(handle);

        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
        {
            TypeReference reference = reader.GetTypeReference(handle);
            return QualifiedName(reader.GetString(reference.Namespace), reader.GetString(reference.Name));
        }

        public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments) => genericType;

        public string GetGenericTypeParameter(object? genericContext, int index) =>
            "!" + index.ToString(CultureInfo.InvariantCulture);

        public string GetGenericMethodParameter(object? genericContext, int index) =>
            "!!" + index.ToString(CultureInfo.InvariantCulture);

        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString();

        public string GetSZArrayType(string elementType) => elementType + "[]";

        public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[*]";

        public string GetByReferenceType(string elementType) => elementType + "&";

        public string GetPointerType(string elementType) => elementType + "*";

        public string GetPinnedType(string elementType) => elementType;

        public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;

        public string GetFunctionPointerType(MethodSignature<string> signature) => "fnptr";

        public string GetTypeFromSpecification(
            MetadataReader reader,
            object? genericContext,
            TypeSpecificationHandle handle,
            byte rawTypeKind) =>
            reader.GetTypeSpecification(handle).DecodeSignature(this, genericContext);

        private static string QualifiedName(string space, string name) => space.Length is 0 ? name : $"{space}.{name}";
    }

    /// <summary>Planted shapes the rule must tell apart: one operation without a sibling and one with.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "MA0182:Internal type is apparently never used", Justification = "A planted fixture the rule reads from compiled metadata; nothing calls it.")]
    internal static class PlantedApi
    {
        /// <summary>A delegate-taking operation without a caller-state overload.</summary>
        /// <param name="value">The value.</param>
        /// <param name="action">The observer.</param>
        /// <returns>The value.</returns>
        public static int Observe(int value, Action<int> action)
        {
            action(value);
            return value;
        }

        /// <summary>A delegate-taking operation with a caller-state overload.</summary>
        /// <param name="value">The value.</param>
        /// <param name="map">The projection.</param>
        /// <returns>The projected value.</returns>
        public static int Transform(int value, Func<int, int> map) => map(value);

        /// <summary>The caller-state overload of <see cref="Transform(int, Func{int, int})"/>.</summary>
        /// <typeparam name="TState">The caller's state.</typeparam>
        /// <param name="value">The value.</param>
        /// <param name="state">State passed to the projection.</param>
        /// <param name="map">The projection.</param>
        /// <returns>The projected value.</returns>
        public static int Transform<TState>(int value, TState state, Func<int, TState, int> map) => map(value, state);
    }
}
