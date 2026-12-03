namespace MonadicTypes.Architecture.Tests.Allocation;

/// <summary>
/// Measures one public operation: the bytes a call allocates on its success path and, where the operation
/// has one, on its failure or <c language="csharp">None</c> path.
/// </summary>
/// <remarks>
/// The failure path is the operation applied to a failed result, an absent option, or a throwing callback,
/// with the error built once in static state so the measurement charges only what the operation adds. An
/// operation with no such branch (a constructor, a factory, an enum value) has no failure probe, and its
/// failure budget is 0.
/// </remarks>
/// <param name="Id">The operation's documentation id.</param>
/// <param name="Success">Measures the bytes one call allocates on the success path.</param>
/// <param name="Failure">Measures the failure or <c language="csharp">None</c> path; absent when there is none.</param>
internal sealed record AllocationProbe(string Id, Func<long> Success, Func<long>? Failure = null);
