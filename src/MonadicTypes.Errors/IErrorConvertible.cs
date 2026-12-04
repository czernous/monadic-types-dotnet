namespace MonadicTypes;

/// <summary>Converts a domain-specific error into a wider error representation.</summary>
/// <typeparam name="TError">Wider error type.</typeparam>
/// <example>
/// <code language="csharp">
/// public sealed record OrderError(string Reason) : IErrorConvertible&lt;Error&gt; { public Error ToError() =&gt; Error.Validation("ORDER_INVALID", Reason); }
/// </code>
/// </example>
public interface IErrorConvertible<out TError> where TError : notnull
{
    /// <summary>Creates the wider error representation.</summary>
    /// <returns>The converted error.</returns>
    /// <example>
    /// <code language="csharp">
    /// ApplicationError error = domainError.ToError();
    /// </code>
    /// </example>
    TError ToError();
}
