namespace MonadicTypes.Architecture.Tests.Allocation;

/// <summary>
/// Every public operation the manifest lists has exactly one allocation budget and one probe that measures it,
/// and nothing else does.
/// </summary>
public sealed class AllocationBudgetCoverageTests
{
    [Fact]
    public void EveryManifestOperationHasABudget()
    {
        IReadOnlyList<string> operations = ApiManifest.OperationIds(ApiManifest.DefaultPath);
        Assert.NotEmpty(operations);
        Assert.NotEmpty(AllocationBudgets.Rows);

        HashSet<string> budgeted = new(StringComparer.Ordinal);
        foreach (AllocationBudget row in AllocationBudgets.Rows)
        {
            budgeted.Add(row.Id);
        }

        HashSet<string> listed = new(operations, StringComparer.Ordinal);
        string[] missing = [.. operations.Where(id => !budgeted.Contains(id))];
        string[] orphaned = [.. AllocationBudgets.Rows.Select(static row => row.Id).Where(id => !listed.Contains(id))];
        Assert.True(
            missing.Length is 0 && orphaned.Length is 0,
            $"Public operations without an allocation budget:{Environment.NewLine}{string.Join(Environment.NewLine, missing)}" +
            $"{Environment.NewLine}Budgets for operations the manifest no longer lists:{Environment.NewLine}" +
            string.Join(Environment.NewLine, orphaned));
    }

    [Fact]
    public void EveryOperationHasOneBudget()
    {
        Assert.NotEmpty(AllocationBudgets.Rows);
        string[] duplicates = [.. AllocationBudgets.Rows
            .GroupBy(static row => row.Id, StringComparer.Ordinal)
            .Where(static group => group.Skip(1).Any())
            .Select(static group => group.Key)];
        Assert.True(duplicates.Length is 0, $"Duplicate budget rows:{Environment.NewLine}{string.Join(Environment.NewLine, duplicates)}");
    }

    [Fact]
    public void EveryBudgetHasAProbe()
    {
        Assert.NotEmpty(AllocationBudgets.Rows);
        Assert.NotEmpty(AllocationProbes.All);

        string[] unprobed = [.. AllocationBudgets.Rows
            .Select(static row => row.Id)
            .Where(static id => !AllocationProbes.All.ContainsKey(id))];
        string[] unbudgeted = [.. AllocationProbes.All.Keys
            .Where(static id => !AllocationBudgets.Rows.Any(row => string.Equals(row.Id, id, StringComparison.Ordinal)))];
        Assert.True(
            unprobed.Length is 0 && unbudgeted.Length is 0,
            $"Budgets without a probe:{Environment.NewLine}{string.Join(Environment.NewLine, unprobed)}" +
            $"{Environment.NewLine}Probes without a budget:{Environment.NewLine}{string.Join(Environment.NewLine, unbudgeted)}");
    }

    [Fact]
    public void EveryNonZeroBudgetStatesAReason()
    {
        Assert.NotEmpty(AllocationBudgets.Rows);
        string[] unexplained = [.. AllocationBudgets.Rows
            .Where(static row => (row.SuccessBytes is not 0 || row.FailureBytes is not 0) && string.IsNullOrWhiteSpace(row.Reason))
            .Select(static row => row.Id)];
        Assert.True(
            unexplained.Length is 0,
            $"Non-zero budgets without a reason:{Environment.NewLine}{string.Join(Environment.NewLine, unexplained)}");
    }

    [Fact]
    public void ABudgetWithoutAFailurePathIsZero()
    {
        Assert.NotEmpty(AllocationBudgets.Rows);
        string[] contradictory = [.. AllocationBudgets.Rows
            .Where(static row => row.FailureBytes is not 0 && AllocationProbes.All.TryGetValue(row.Id, out AllocationProbe? probe) && probe.Failure is null)
            .Select(static row => row.Id)];
        Assert.True(
            contradictory.Length is 0,
            $"Failure budgets on operations with no failure path:{Environment.NewLine}{string.Join(Environment.NewLine, contradictory)}");
    }
}
