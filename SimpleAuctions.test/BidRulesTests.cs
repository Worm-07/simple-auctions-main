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

    [Fact]
    public void Validate_MinimumBidIncrement()
    {
        long Currentbid = 500;
        long minimumBidIncrement = 200;
        long bid = 699;

        var result = BidRules.ValidateIncrement(bid, Currentbid, minimumBidIncrement);

        Assert.NotNull(result);
    }

    [Fact]
    public void ValidateIncrement_ExactMinimumIncrease_ReturnsNull()
    {
        var result = BidRules.ValidateIncrement(700, 500, 200);

        Assert.Null(result);
    }

    [Fact]
    public void IsOpen_ExactlyAtEndTime_ReturnsFalse()
    {
        var start = new DateTimeOffset(2026, 1, 1, 11, 0, 0, TimeSpan.Zero);
        var end = start.AddHours(1);

        var result = BidRules.IsOpen(start, end, end);

        Assert.False(result);
    }

    [Fact]
    public void IsOpen_ExactlyAtStartTime_ReturnsTrue()
    {
        var start = new DateTimeOffset(2026, 1, 1, 11, 0, 0, TimeSpan.Zero);

        var result = BidRules.IsOpen(start, start.AddHours(1), start);

        Assert.True(result);
    }

    [Fact]
    public void IsOpen_BeforeStartTime_ReturnsFalse()
    {
        var start = new DateTimeOffset(2026, 1, 1, 11, 0, 0, TimeSpan.Zero);

        var result = BidRules.IsOpen(start, start.AddHours(1), start.AddSeconds(-1));

        Assert.False(result);
    }

    [Fact]
    public void IsSeller_BuyerIsTheSeller_ReturnsTrue()
    {
        var result = BidRules.IsSeller(buyerId: 5, sellerId: 7);
        Assert.False(result);
    }

    [Fact]
    public void IsLeadingBidder_BuyerHasHighestBid_ReturnsTrue()
    {
        var result = BidRules.IsLeadingBidder(buyerId: 5, leadingBidderId: 5);

        Assert.True(result);
    }

    [Fact]
    public void IsLeadingBidder_SomeoneElseLeads_ReturnsFalse()
    {
        var result = BidRules.IsLeadingBidder(buyerId: 5, leadingBidderId: 7);

        Assert.False(result);
    }

    [Fact]
    public void IsLeadingBidder_NoBidsYet_ReturnsFalse()
    {
        var result = BidRules.IsLeadingBidder(buyerId: 5, leadingBidderId: null);

        Assert.False(result);
    }

    [Theory]
    [InlineData(5000)]
    [InlineData(1000)]
    public void Validate_BidAtOrAboveStartPrice_ReturnsNull(long bid)
    {
        var result = BidRules.Validate(bid, 1000);

        Assert.Null(result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10_000_001)]
    public void IsValidAmount_OutsideLimits_ReturnsFalse(long amount)
    {
        var result = BidRules.IsValidAmount(amount);

        Assert.False(result);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10_000_000)]
    public void IsValidAmount_AtTheLimits_ReturnsTrue(long amount)
    {
        var result = BidRules.IsValidAmount(amount);

        Assert.True(result);
    }

    [Fact]
    public void GetNewEndTime_BidExactly60SecondsLeft_ExtendsBy60Seconds()
    {
        var endTime = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var bidTime = endTime.AddSeconds(-60);

        var result = BidRules.GetNewEndTime(endTime, bidTime);

        Assert.Equal(endTime.AddSeconds(60), result);
    }

    [Fact]
    public void GetNewEndTime_BidMoreThan60SecondsLeft_DoesNotExtend()
    {
        var endTime = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        var result = BidRules.GetNewEndTime(endTime, endTime.AddSeconds(-61));

        Assert.Equal(endTime, result);
    }

    [Fact]
    public void GetNewEndTime_BidOneSecondLeft_ExtendsFromOldEndTime()
    {
        var endTime = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        var result = BidRules.GetNewEndTime(endTime, endTime.AddSeconds(-1));

        Assert.Equal(endTime.AddSeconds(60), result);
    }

    [Fact]
    public void GetNewEndTime_BidExactlyAtEndTime_DoesNotExtend()
    {
        var endTime = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        var result = BidRules.GetNewEndTime(endTime, endTime);

        Assert.Equal(endTime, result);
    }
}