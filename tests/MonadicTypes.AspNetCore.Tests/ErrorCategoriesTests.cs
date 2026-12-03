using System.Globalization;

namespace MonadicTypes.AspNetCore.Tests;

/// <summary>
/// <see cref="ErrorType"/> is a byte, so a set of categories must hold all 256 values without two sharing a bit:
/// a 32-bit mask aliases a value with the one 32 below it as soon as the enum grows past 31 members.
/// </summary>
public sealed class ErrorCategoriesTests
{
    [Fact]
    public void Add_KeepsEveryPossibleValueDistinct()
    {
        Span<uint> seen = stackalloc uint[ErrorCategories.SetWords];
        for (int first = 0; first <= byte.MaxValue; first++)
        {
            seen.Clear();
            Assert.True(ErrorCategories.Add(seen, (ErrorType)first));
            for (int other = 0; other <= byte.MaxValue; other++)
            {
                if (other != first)
                {
                    Assert.True(
                        ErrorCategories.Add(seen, (ErrorType)other),
                        string.Create(
                            CultureInfo.InvariantCulture,
                            $"{other} was reported as already present after only {first} was added."));
                }
            }

            Assert.False(ErrorCategories.Add(seen, (ErrorType)first));
        }
    }

    [Theory]
    [InlineData(ErrorType.Uninitialized, false)]
    [InlineData(ErrorType.Failure, true)]
    [InlineData(ErrorType.Custom, true)]
    [InlineData(ErrorType.NotImplemented, true)]
    [InlineData(ErrorType.NotImplemented + 1, false)]
    public void IsNameable_AcceptsExactlyTheInitializedCategories(ErrorType type, bool expected) =>
        Assert.Equal(expected, ErrorCategories.IsNameable(type));
}
