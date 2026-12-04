using System.Runtime.CompilerServices;

namespace MonadicTypes;

/// <summary>Factories for results whose success case carries no data.</summary>
/// <example>
/// <code language="csharp">
/// Result&lt;Unit, SaveError&gt; saved = receipt.IsStored ? Result.Ok&lt;SaveError&gt;() : Result.Fail(SaveError.WriteFailed);
/// </code>
/// </example>
public static class Result
{
    /// <summary>Creates a successful unit result.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Unit, SaveError&gt; saved = Result.Ok&lt;SaveError&gt;();
    /// </code>
    /// </example>
    /// <typeparam name="E">Failure type.</typeparam>
    /// <returns>A successful result carrying <see cref="Unit.Value"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<Unit, E> Ok<E>() where E : notnull =>
        Result<Unit, E>.Ok(Unit.Value);

    /// <summary>Creates a failed unit result containing <paramref name="error"/>.</summary>
    /// <example>
    /// <code language="csharp">
    /// Result&lt;Unit, SaveError&gt; saved = Result.Fail(SaveError.WriteFailed);
    /// </code>
    /// </example>
    /// <typeparam name="E">Failure type.</typeparam>
    /// <param name="error">Error to contain.</param>
    /// <returns>A failed result containing <paramref name="error"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Result<Unit, E> Fail<E>(E error) where E : notnull =>
        Result<Unit, E>.Fail(error);
}
