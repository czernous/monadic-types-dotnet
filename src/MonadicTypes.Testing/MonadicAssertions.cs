namespace MonadicTypes.Testing;

/// <summary>Provides framework-neutral assertions for tests of monadic values.</summary>
public static class MonadicAssertions
{
    /// <summary>Returns the successful value or throws a test assertion exception.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <typeparam name="TError">Error type.</typeparam>
    /// <param name="result">Result to inspect.</param>
    /// <param name="message">Optional context included in the failure message.</param>
    /// <returns>The successful value.</returns>
    /// <exception cref="MonadicAssertionException"><paramref name="result"/> is not successful.</exception>
    public static T ValueOrFail<T, TError>(this Result<T, TError> result, string? message = null)
        where TError : notnull => result.IsSuccess
            ? result.Value
            : throw Failure(message, $"Expected a successful Result, but received {Describe(result)}.");

    /// <summary>Returns the present value or throws a test assertion exception.</summary>
    /// <typeparam name="T">Contained value type.</typeparam>
    /// <param name="option">Option to inspect.</param>
    /// <param name="message">Optional context included in the failure message.</param>
    /// <returns>The present value.</returns>
    /// <exception cref="MonadicAssertionException"><paramref name="option"/> is <c language="csharp">None</c>.</exception>
    public static T ValueOrFail<T>(this Option<T> option, string? message = null) => option.IsSome
        ? option.Value
        : throw Failure(message, "Expected a Some Option, but received None.");

    /// <summary>Returns the failure error or throws a test assertion exception.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <typeparam name="TError">Error type.</typeparam>
    /// <param name="result">Result to inspect.</param>
    /// <param name="message">Optional context included in the failure message.</param>
    /// <returns>The failure error.</returns>
    /// <exception cref="MonadicAssertionException"><paramref name="result"/> is not failed.</exception>
    public static TError ErrorOrFail<T, TError>(this Result<T, TError> result, string? message = null)
        where TError : notnull => result.IsFailure
            ? result.Error
            : throw Failure(message, $"Expected a failed Result, but received {Describe(result)}.");

    /// <summary>Asserts that a result is successful and returns it for further checks.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <typeparam name="TError">Error type.</typeparam>
    /// <param name="result">Result to inspect.</param>
    /// <param name="message">Optional context included in the failure message.</param>
    /// <returns>The unchanged result.</returns>
    /// <exception cref="MonadicAssertionException"><paramref name="result"/> is not successful.</exception>
    public static Result<T, TError> ShouldBeOk<T, TError>(this Result<T, TError> result, string? message = null)
        where TError : notnull => result.IsSuccess
            ? result
            : throw Failure(message, $"Expected a successful Result, but received {Describe(result)}.");

    /// <summary>Asserts that a result is failed and returns it for further checks.</summary>
    /// <typeparam name="T">Success value type.</typeparam>
    /// <typeparam name="TError">Error type.</typeparam>
    /// <param name="result">Result to inspect.</param>
    /// <param name="message">Optional context included in the failure message.</param>
    /// <returns>The unchanged result.</returns>
    /// <exception cref="MonadicAssertionException"><paramref name="result"/> is not failed.</exception>
    public static Result<T, TError> ShouldBeError<T, TError>(this Result<T, TError> result, string? message = null)
        where TError : notnull => result.IsFailure
            ? result
            : throw Failure(message, $"Expected a failed Result, but received {Describe(result)}.");

    /// <summary>Asserts that an option is present and returns it for further checks.</summary>
    /// <typeparam name="T">Contained value type.</typeparam>
    /// <param name="option">Option to inspect.</param>
    /// <param name="message">Optional context included in the failure message.</param>
    /// <returns>The unchanged option.</returns>
    /// <exception cref="MonadicAssertionException"><paramref name="option"/> is <c language="csharp">None</c>.</exception>
    public static Option<T> ShouldBeSome<T>(this Option<T> option, string? message = null) => option.IsSome
        ? option
        : throw Failure(message, "Expected a Some Option, but received None.");

    /// <summary>Asserts that an option is empty and returns it for further checks.</summary>
    /// <typeparam name="T">Contained value type.</typeparam>
    /// <param name="option">Option to inspect.</param>
    /// <param name="message">Optional context included in the failure message.</param>
    /// <returns>The unchanged option.</returns>
    /// <exception cref="MonadicAssertionException"><paramref name="option"/> is <c language="csharp">Some</c>.</exception>
    public static Option<T> ShouldBeNone<T>(this Option<T> option, string? message = null) => option.IsNone
        ? option
        : throw Failure(message, "Expected a None Option, but received Some.");

    private static string Describe<T, TError>(Result<T, TError> result) where TError : notnull => result switch
    {
        { IsInitialized: false } => "Uninitialized",
        { IsSuccess: true } => "Success",
        _ => "Failure",
    };

    private static MonadicAssertionException Failure(string? message, string detail) =>
        new(string.IsNullOrWhiteSpace(message) ? detail : $"{message}: {detail}");
}
