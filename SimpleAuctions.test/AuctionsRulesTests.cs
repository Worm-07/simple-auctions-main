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

    // TESTERNA LÄGGS TILL HÄR
}
