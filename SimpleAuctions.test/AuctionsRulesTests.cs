using SimpleAuctions.DTOs;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class AuctionRulesTests
{
    // En fast tid så att testerna alltid ger samma resultat, oavsett när de körs
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    // Skapar en giltig auktion där man bara ändrar det fält testet handlar om
    private static CreateAuctionDto Dto(
        long startPrice = 1000,
        long? minimumBidIncrement = null,
        DateTimeOffset? startTime = null,
        DateTimeOffset? endTime = null,
        string? description = null)
        => new(null, description, startPrice, minimumBidIncrement, startTime, endTime);

    // Cykel 2 och 10, startpris mellan 1 och 10 000 000 kr
    [Theory]
    [InlineData(0L)]
    [InlineData(-100L)]
    [InlineData(10_000_001L)]
    public void Validate_RejectsStartPriceOutsideRange(long startPrice)
    {
        var (auction, error) = AuctionRules.Validate(Dto(startPrice: startPrice), Now);

        Assert.Null(auction);
        Assert.Equal("StartPrice must be between 1 and 10000000.", error);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(10_000_000L)]
    public void Validate_AcceptsStartPriceWithinRange(long startPrice)
    {
        var (auction, error) = AuctionRules.Validate(Dto(startPrice: startPrice), Now);

        Assert.Null(error);
        Assert.Equal(startPrice, auction!.StartPrice);
    }

    // Cykel 3, minsta budhöjning, standard 10 kr och minst 1 kr
    [Fact]
    public void Validate_UsesTenAsDefaultMinimumBidIncrement()
    {
        var (auction, _) = AuctionRules.Validate(Dto(minimumBidIncrement: null), Now);

        Assert.Equal(10L, auction!.MinimumBidIncrement);
    }

    // Cykel 10, minsta budhöjning mellan 1 och 10 000 000 kr
    [Theory]
    [InlineData(0L)]
    [InlineData(-5L)]
    [InlineData(10_000_001L)]
    public void Validate_RejectsMinimumBidIncrementOutsideRange(long increment)
    {
        var (auction, error) = AuctionRules.Validate(Dto(minimumBidIncrement: increment), Now);

        Assert.Null(auction);
        Assert.Equal("MinimumBidIncrement must be between 1 and 10000000.", error);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(10_000_000L)]
    public void Validate_AcceptsMinimumBidIncrementWithinRange(long increment)
    {
        var (auction, error) = AuctionRules.Validate(Dto(minimumBidIncrement: increment), Now);

        Assert.Null(error);
        Assert.Equal(increment, auction!.MinimumBidIncrement);
    }

    // Cykel 4, starttid, standard nu och inte bakåt i tiden
    [Fact]
    public void Validate_UsesNowAsStartTime_WhenStartTimeIsMissing()
    {
        var (auction, _) = AuctionRules.Validate(Dto(startTime: null), Now);

        Assert.Equal(Now, auction!.StartTime);
    }

    // Cykel 9, starttiden får ligga högst 1 minut bakåt (ersätter testet för bakåt i tiden)
    [Fact]
    public void Validate_RejectsStartTimeMoreThanOneMinuteInThePast()
    {
        var (auction, error) = AuctionRules.Validate(Dto(startTime: Now.AddSeconds(-61)), Now);

        Assert.Null(auction);
        Assert.Equal("StartTime cannot be more than 1 minute in the past.", error);
    }

    [Fact]
    public void Validate_AcceptsStartTimeUpToOneMinuteInThePast()
    {
        var (auction, error) = AuctionRules.Validate(Dto(startTime: Now.AddSeconds(-60)), Now);

        Assert.Null(error);
        Assert.Equal(Now.AddSeconds(-60), auction!.StartTime);
    }

    [Fact]
    public void Validate_AcceptsStartTimeExactlyNow()
    {
        var (_, error) = AuctionRules.Validate(Dto(startTime: Now), Now);

        Assert.Null(error);
    }

    // Cykel 5, sluttid mellan 1 timme och 7 dagar, standard 7 dagar
    [Fact]
    public void Validate_UsesSevenDaysAsDefaultDuration_WhenEndTimeIsMissing()
    {
        var start = Now.AddHours(2);

        var (auction, _) = AuctionRules.Validate(Dto(startTime: start, endTime: null), Now);

        Assert.Equal(start.AddDays(7), auction!.EndTime);
    }

    [Theory]
    [InlineData(3599)]    // 1 sekund kortare än 1 timme
    [InlineData(604801)]  // 1 sekund längre än 7 dagar
    [InlineData(0)]       // slutar samtidigt som den startar
    [InlineData(-3600)]   // slutar före start
    public void Validate_RejectsEndTimeOutsideOneHourToSevenDays(int seconds)
    {
        var (auction, error) = AuctionRules.Validate(
            Dto(startTime: Now, endTime: Now.AddSeconds(seconds)), Now);

        Assert.Null(auction);
        Assert.Equal("EndTime must be between 1 hour and 7 days after StartTime.", error);
    }

    [Theory]
    [InlineData(3600)]    // exakt 1 timme
    [InlineData(259200)]  // 3 dagar
    [InlineData(604800)]  // exakt 7 dagar
    public void Validate_AcceptsEndTimeBetweenOneHourAndSevenDays(int seconds)
    {
        var (auction, error) = AuctionRules.Validate(
            Dto(startTime: Now, endTime: Now.AddSeconds(seconds)), Now);

        Assert.Null(error);
        Assert.Equal(Now.AddSeconds(seconds), auction!.EndTime);
    }

    // Cykel 6, alla tider sparas i UTC
    [Fact]
    public void Validate_ConvertsTimesToUtc()
    {
        var swedishTime = new DateTimeOffset(2030, 1, 2, 13, 0, 0, TimeSpan.FromHours(1));

        var (auction, _) = AuctionRules.Validate(Dto(startTime: swedishTime), Now);

        Assert.Equal(TimeSpan.Zero, auction!.StartTime.Offset);
        Assert.Equal(TimeSpan.Zero, auction.EndTime.Offset);
        Assert.Equal(new DateTimeOffset(2030, 1, 2, 12, 0, 0, TimeSpan.Zero), auction.StartTime);
    }

    // Cykel 11, beskrivningen är valfri och högst 2000 tecken
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_StoresMissingDescriptionAsNull(string? description)
    {
        var (auction, error) = AuctionRules.Validate(Dto(description: description), Now);

        Assert.Null(error);
        Assert.Null(auction!.Description);
    }

    [Fact]
    public void Validate_TrimsDescription()
    {
        var (auction, _) = AuctionRules.Validate(Dto(description: " Välskött bil "), Now);

        Assert.Equal("Välskött bil", auction!.Description);
    }

    [Fact]
    public void Validate_AcceptsDescriptionOf2000Characters()
    {
        var (_, error) = AuctionRules.Validate(Dto(description: new string('a', 2000)), Now);

        Assert.Null(error);
    }

    [Fact]
    public void Validate_RejectsDescriptionLongerThan2000Characters()
    {
        var (auction, error) = AuctionRules.Validate(Dto(description: new string('a', 2001)), Now);

        Assert.Null(auction);
        Assert.Equal("Description can be at most 2000 characters.", error);
    }

    // TESTERNA LÄGGS TILL HÄR
}
