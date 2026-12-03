using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Mvc;

namespace MonadicTypes.AspNetCore.OpenApi;

/// <summary>
/// JSON metadata for <see cref="ProblemDetails"/>, the payload <c language="csharp">ProblemHttpResult</c> writes,
/// so the OpenAPI document can describe it without the reflection-based resolver.
/// </summary>
/// <remarks>
/// It reproduces what the System.Text.Json source generator emits for the type (property names, order, null
/// handling and the extension-data member) with two differences that the shipping rules require: no attribute
/// providers, which the generator implements with <c language="csharp">Type.GetProperty</c> and
/// <c language="csharp">Type.GetConstructor</c>, and no captured lambda, because the properties are added to the
/// type's metadata after it is created rather than from an initializer that would have to capture the options.
/// <c language="csharp">OpenApiDocumentSnapshotTests</c> pins the published schema on both target frameworks.
/// </remarks>
internal sealed class ProblemDetailsJsonMetadata : IJsonTypeInfoResolver
{
    /// <summary>Gets the shared resolver; it holds no state.</summary>
    public static ProblemDetailsJsonMetadata Instance { get; } = new();

    /// <inheritdoc />
    public JsonTypeInfo? GetTypeInfo(Type type, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(options);
        return type switch
        {
            _ when type == typeof(ProblemDetails) => CreateProblemDetails(options),
            _ when type == typeof(IDictionary<string, object>) => CreateExtensions(options),
            _ when type == typeof(string) => CreateValue<string?>(options, JsonMetadataServices.StringConverter),
            _ when type == typeof(int) => CreateValue<int>(options, JsonMetadataServices.Int32Converter),
            _ when type == typeof(int?) => CreateValue<int?>(options, JsonMetadataServices.GetNullableConverter<int>(options)),
            _ when type == typeof(object) => CreateValue<object?>(options, JsonMetadataServices.ObjectConverter),
            _ => null,
        };
    }

    /// <summary>The object metadata, with its properties added after creation.</summary>
    /// <param name="options">The options the metadata belongs to.</param>
    /// <returns>The metadata for <see cref="ProblemDetails"/>.</returns>
    private static JsonTypeInfo<ProblemDetails> CreateProblemDetails(JsonSerializerOptions options)
    {
        if (RuntimeConverter<ProblemDetails>(options) is { } custom)
        {
            return custom;
        }

        JsonTypeInfo<ProblemDetails> info = JsonMetadataServices.CreateObjectInfo(options, new JsonObjectInfoValues<ProblemDetails>
        {
            ObjectCreator = static () => new ProblemDetails(),
            PropertyMetadataInitializer = static _ => [],
        });
        info.Properties.Add(Text(options, "Type", "type", -5, static problem => ((ProblemDetails)problem).Type, static (problem, value) => ((ProblemDetails)problem).Type = value));
        info.Properties.Add(Text(options, "Title", "title", -4, static problem => ((ProblemDetails)problem).Title, static (problem, value) => ((ProblemDetails)problem).Title = value));
        info.Properties.Add(Status(options));
        info.Properties.Add(Text(options, "Detail", "detail", -2, static problem => ((ProblemDetails)problem).Detail, static (problem, value) => ((ProblemDetails)problem).Detail = value));
        info.Properties.Add(Text(options, "Instance", "instance", -1, static problem => ((ProblemDetails)problem).Instance, static (problem, value) => ((ProblemDetails)problem).Instance = value));
        info.Properties.Add(Extensions(options));
        return info;
    }

    /// <summary>One string member, omitted when null, in the generator's order.</summary>
    /// <param name="options">The options the metadata belongs to.</param>
    /// <param name="name">The CLR property name.</param>
    /// <param name="jsonName">The JSON member name.</param>
    /// <param name="order">The member's position; RFC 9457 members come first.</param>
    /// <param name="getter">Reads the member.</param>
    /// <param name="setter">Writes the member.</param>
    /// <returns>The property metadata.</returns>
    private static JsonPropertyInfo Text(
        JsonSerializerOptions options,
        string name,
        string jsonName,
        int order,
        Func<object, string?> getter,
        Action<object, string?> setter)
    {
        JsonPropertyInfo property = JsonMetadataServices.CreatePropertyInfo(options, new JsonPropertyInfoValues<string?>
        {
            IsProperty = true,
            IsPublic = true,
            DeclaringType = typeof(ProblemDetails),
            Getter = getter,
            Setter = setter,
            IgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyName = name,
            JsonPropertyName = jsonName,
        });
        property.Order = order;
        return property;
    }

    /// <summary>The HTTP status member, omitted when null.</summary>
    /// <param name="options">The options the metadata belongs to.</param>
    /// <returns>The property metadata.</returns>
    private static JsonPropertyInfo Status(JsonSerializerOptions options)
    {
        JsonPropertyInfo property = JsonMetadataServices.CreatePropertyInfo(options, new JsonPropertyInfoValues<int?>
        {
            IsProperty = true,
            IsPublic = true,
            DeclaringType = typeof(ProblemDetails),
            Getter = static problem => ((ProblemDetails)problem).Status,
            Setter = static (problem, value) => ((ProblemDetails)problem).Status = value,
            IgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyName = "Status",
            JsonPropertyName = "status",
        });
        property.Order = -3;

        // A property added after its type's metadata is created does not inherit the options' number handling
        // the way generated metadata does; state it, so "status" reads and documents as it always has.
        property.NumberHandling = options.NumberHandling;
        return property;
    }

    /// <summary>The extension-data member, which carries every member RFC 9457 does not name.</summary>
    /// <param name="options">The options the metadata belongs to.</param>
    /// <returns>The property metadata.</returns>
    private static JsonPropertyInfo Extensions(JsonSerializerOptions options)
    {
        JsonPropertyInfo property = JsonMetadataServices.CreatePropertyInfo(options, new JsonPropertyInfoValues<IDictionary<string, object>>
        {
            IsProperty = true,
            IsPublic = true,
            DeclaringType = typeof(ProblemDetails),
            Getter = static problem => ((ProblemDetails)problem).Extensions!,
            Setter = static (problem, value) => ((ProblemDetails)problem).Extensions = value!,
            IsExtensionData = true,
            PropertyName = "Extensions",
        });
        property.IsGetNullable = false;
        property.IsSetNullable = false;
        return property;
    }

    /// <summary>The dictionary that holds extension members.</summary>
    /// <param name="options">The options the metadata belongs to.</param>
    /// <returns>The collection metadata.</returns>
    private static JsonTypeInfo<IDictionary<string, object>> CreateExtensions(JsonSerializerOptions options) =>
        RuntimeConverter<IDictionary<string, object>>(options)
        ?? JsonMetadataServices.CreateIDictionaryInfo<IDictionary<string, object>, string, object>(
            options,
            new JsonCollectionInfoValues<IDictionary<string, object>>
            {
                ObjectCreator = static () => new Dictionary<string, object>(StringComparer.Ordinal),
            });

    /// <summary>A value type's metadata, honouring a converter the caller registered for it.</summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="options">The options the metadata belongs to.</param>
    /// <param name="converter">The built-in converter to use otherwise.</param>
    /// <returns>The value metadata.</returns>
    private static JsonTypeInfo<T> CreateValue<T>(JsonSerializerOptions options, JsonConverter<T> converter) =>
        RuntimeConverter<T>(options) ?? JsonMetadataServices.CreateValueInfo<T>(options, converter);

    /// <summary>Metadata over a converter the caller registered for <typeparamref name="T"/>, as the generator does.</summary>
    /// <typeparam name="T">The type to convert.</typeparam>
    /// <param name="options">The options holding the caller's converters.</param>
    /// <returns>The metadata, or <see langword="null"/> when no registered converter handles the type.</returns>
    /// <exception cref="InvalidOperationException">A registered converter factory returns no converter.</exception>
    private static JsonTypeInfo<T>? RuntimeConverter<T>(JsonSerializerOptions options)
    {
        foreach (JsonConverter? converter in options.Converters)
        {
            if (converter?.CanConvert(typeof(T)) is true)
            {
                JsonConverter resolved = converter is JsonConverterFactory factory
                    ? factory.CreateConverter(typeof(T), options)
                        ?? throw new InvalidOperationException($"The converter factory for {typeof(T)} returned no converter.")
                    : converter;
                return JsonMetadataServices.CreateValueInfo<T>(options, resolved);
            }
        }

        return null;
    }
}
