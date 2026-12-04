using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class BidRulesTests
{
    [Fact]
    public void Validate_BidLowerThanStartPrice_ReturnsError()
    {
        //Arrange
        long startPrice = 1000;
        long bid = 500;

        //Act
        var result = BidRules.Validate(bid, startPrice);

        //Assert
        Assert.NotNull(result);
    }

    [Theory]
    [InlineData(5000)]
    [InlineData(1000)]
    public void Validate_BidAtOrAboveStartPrice_ReturnsNull(long bid)
    {
        var result = BidRules.Validate(bid, 1000);

        Assert.Null(result);
    }
}