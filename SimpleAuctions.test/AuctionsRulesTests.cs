using SimpleAuctions.DTOs;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class AuctionRulesTests
{
    // En fast tid så att testerna alltid ger samma resultat, oavsett när de körs
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    // Skapar en giltig auktion där man bara ändrar det fält testet handlar om
    private static CreateAuctionDto Dto(
        int carId = 1,
        long startPrice = 1000,
        long? minimumBidIncrement = null,
        DateTimeOffset? startTime = null,
        DateTimeOffset? endTime = null)
        => new(carId, startPrice, minimumBidIncrement, startTime, endTime);

    // Cykel 1, bilen måste finnas
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_RejectsInvalidCarId(int carId)
    {
        var (auction, error) = AuctionRules.Validate(Dto(carId: carId), Now);

        Assert.Null(auction);
        Assert.Equal("A valid carId is required.", error);
    }

    // Cykel 2, startpris minst 1 kr
    [Theory]
    [InlineData(0L)]
    [InlineData(-100L)]
    public void Validate_RejectsStartPriceBelowOne(long startPrice)
    {
        var (auction, error) = AuctionRules.Validate(Dto(startPrice: startPrice), Now);

        Assert.Null(auction);
        Assert.Equal("StartPrice must be at least 1.", error);
    }

    [Fact]
    public void Validate_AcceptsStartPriceOfOne()
    {
        var (auction, error) = AuctionRules.Validate(Dto(startPrice: 1), Now);

        Assert.Null(error);
        Assert.Equal(1L, auction!.StartPrice);
    }

    // Cykel 3, minsta budhöjning, standard 10 kr och minst 1 kr
    [Fact]
    public void Validate_UsesTenAsDefaultMinimumBidIncrement()
    {
        var (auction, _) = AuctionRules.Validate(Dto(minimumBidIncrement: null), Now);

        Assert.Equal(10L, auction!.MinimumBidIncrement);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-5L)]
    public void Validate_RejectsMinimumBidIncrementBelowOne(long increment)
    {
        var (auction, error) = AuctionRules.Validate(Dto(minimumBidIncrement: increment), Now);

        Assert.Null(auction);
        Assert.Equal("MinimumBidIncrement must be at least 1.", error);
    }

    [Fact]
    public void Validate_AcceptsMinimumBidIncrementOfOne()
    {
        var (auction, error) = AuctionRules.Validate(Dto(minimumBidIncrement: 1), Now);

        Assert.Null(error);
        Assert.Equal(1L, auction!.MinimumBidIncrement);
    }

    // Cykel 4, starttid, standard nu och inte bakåt i tiden
    [Fact]
    public void Validate_UsesNowAsStartTime_WhenStartTimeIsMissing()
    {
        var (auction, _) = AuctionRules.Validate(Dto(startTime: null), Now);

        Assert.Equal(Now, auction!.StartTime);
    }

    [Fact]
    public void Validate_RejectsStartTimeInThePast()
    {
        var (auction, error) = AuctionRules.Validate(Dto(startTime: Now.AddSeconds(-1)), Now);

        Assert.Null(auction);
        Assert.Equal("StartTime cannot be in the past.", error);
    }

    [Fact]
    public void Validate_AcceptsStartTimeExactlyNow()
    {
        var (_, error) = AuctionRules.Validate(Dto(startTime: Now), Now);

        Assert.Null(error);
    }

    // TESTERNA LÄGGS TILL HÄR
}
