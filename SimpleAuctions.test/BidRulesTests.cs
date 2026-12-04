using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class BidRulesTests
{
    [Theory]
    [InlineData(1L)]
    [InlineData(100L)]
    [InlineData(150000L)]
    public void Validate_ReturnsNull_WhenAmountIsPositive(long amount)
    {
        Assert.Null(BidRules.Validate(amount));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    [InlineData(-100L)]
    public void Validate_ReturnsError_WhenAmountIsZeroOrNegative(long amount)
    {
        Assert.Equal("Amount must be greater than zero.", BidRules.Validate(amount));
    }
}