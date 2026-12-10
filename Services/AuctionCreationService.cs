using SimpleAuctions.DTOs;
using SimpleAuctions.Models;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Services;

public enum CreateAuctionStatus { Created, Invalid, Conflict }

public record CreateAuctionResult(CreateAuctionStatus Status, Auction? Auction, string? Error);

public class AuctionCreationService(ICarRepository cars, IAuctionRepository auctions, TimeProvider clock)
{
    public async Task<CreateAuctionResult> Create(CreateAuctionDto data, int sellerId)
    {
        DateTimeOffset now = clock.GetUtcNow();

        // Cykel 12, bilen kontrolleras
        var (car, carError) = CarRules.Validate(data.Car, now);
        if (car is null)
            return new(CreateAuctionStatus.Invalid, null, carError);

        var (auction, auctionError) = AuctionRules.Validate(data, now);
        if (auction is null)
            return new(CreateAuctionStatus.Invalid, null, auctionError);

        // Cykel 12, en ny bil skapas
        int carId = (await cars.Create(car)).Id;

        Auction created = await auctions.Create(carId, sellerId, auction);
        return new(CreateAuctionStatus.Created, created, null);
    }
}
