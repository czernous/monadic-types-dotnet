using System.Runtime.CompilerServices;

namespace MonadicTypes;

/// <summary>Converts options to nullable application-boundary values.</summary>
/// <example>
/// <code language="csharp">
/// string? email = user.Email.ToNullable();
/// </code>
/// </example>
public static class OptionNullableExtensions
{
    /// <summary>Conversions for an option of a reference type.</summary>
    /// <typeparam name="T">Contained reference type.</typeparam>
    /// <param name="option">Option to convert.</param>
    extension<T>(in Option<T> option) where T : class
    {
        /// <summary>Returns the contained reference, or null for None.</summary>
        /// <returns>The contained reference, or <see langword="null"/> for None.</returns>
        /// <example>
        /// <code language="csharp">
        /// Option&lt;User&gt; user = Option.FromNullable(nullableUser);
        /// User? value = user.ToNullable();
        /// </code>
        /// </example>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T? ToNullable() => option.TryGetValue(out T? value) ? value : null;
    }

    /// <summary>Conversions for an option of a value type.</summary>
    /// <typeparam name="T">Contained value type.</typeparam>
    /// <param name="option">Option to convert.</param>
    extension<T>(in Option<T> option) where T : struct
    {
        /// <summary>Returns the contained nullable value, or null for None.</summary>
        /// <returns>The contained value, or <see langword="null"/> for None.</returns>
        /// <example>
        /// <code language="csharp">
        /// Option&lt;int&gt; age = Option&lt;int&gt;.Some(42);
        /// int? value = age.ToNullableValue();
        /// </code>
        /// </example>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public T? ToNullableValue() => option.TryGetValue(out T value) ? value : null;
    }
}
