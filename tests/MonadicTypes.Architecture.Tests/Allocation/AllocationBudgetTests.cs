using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace MonadicTypes.Architecture.Tests.Allocation;

/// <summary>
/// Holds every public operation to its allocation budget in both directions: over budget is a regression, and
/// under budget is an improvement the table has not recorded yet.
/// </summary>
/// <remarks>
/// The allocation counter is per thread, so other tests running in parallel cannot inflate a figure; the
/// collection still runs alone so that the JIT and the thread pool are quiet while the figures are taken.
/// </remarks>
[Collection(nameof(AllocationMeasurement))]
public sealed class AllocationBudgetTests
{
    public static TheoryData<string> Operations()
    {
        TheoryData<string> operations = [];
        foreach (AllocationBudget row in AllocationBudgets.Rows)
        {
            operations.Add(row.Id);
        }

        return operations;
    }

    [Fact]
    public void ThereAreBudgetsToMeasure() => Assert.NotEmpty(AllocationBudgets.Rows);

    [Theory]
    [MemberData(nameof(Operations))]
    public void BudgetIsMet(string id)
    {
        (AllocationBudget budget, long success, long? failure) = Measure(id);
        Assert.True(
            success <= budget.SuccessBytes && (failure ?? 0) <= budget.FailureBytes,
            string.Create(
                CultureInfo.InvariantCulture,
                $"{id} allocates over its budget: success {success} B (budget {budget.SuccessBytes} B), failure {Describe(failure)} (budget {budget.FailureBytes} B). An allocation added to a public operation is a regression; remove it rather than raising the budget."));
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public void BudgetIsTight(string id)
    {
        (AllocationBudget budget, long success, long? failure) = Measure(id);
        bool successTight = budget.HostDependent || budget.Throwing.HasFlag(ThrowingPaths.Success) || success >= budget.SuccessBytes;
        bool failureTight = budget.HostDependent || budget.Throwing.HasFlag(ThrowingPaths.Failure) || (failure ?? 0) >= budget.FailureBytes;
        Assert.True(
            successTight && failureTight,
            string.Create(
                CultureInfo.InvariantCulture,
                $"{id} allocates under its budget: success {success} B (budget {budget.SuccessBytes} B), failure {Describe(failure)} (budget {budget.FailureBytes} B). Lower the budget in AllocationBudgets to the measured figure, so the improvement cannot be lost unnoticed."));
    }

    private static (AllocationBudget Budget, long Success, long? Failure) Measure(string id)
    {
        AllocationBudget budget = AllocationBudgets.Rows.Single(row => string.Equals(row.Id, id, StringComparison.Ordinal));
        AllocationProbe probe = AllocationProbes.All[id];
        return (budget, probe.Success(), probe.Failure?.Invoke());
    }

    private static string Describe(long? failure) => failure is { } bytes ? string.Create(CultureInfo.InvariantCulture, $"{bytes} B") : "n/a";
}

/// <summary>Runs the allocation measurements with nothing else in flight.</summary>
[SuppressMessage("Maintainability", "CA1515:Consider making public types internal", Justification = "xUnit discovers collection definitions only among public types; an internal one would leave the measurements running in parallel with everything else.")]
[CollectionDefinition(nameof(AllocationMeasurement), DisableParallelization = true)]
public sealed class AllocationMeasurement;
