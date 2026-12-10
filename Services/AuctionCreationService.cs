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

        // Cykel 13, en befintlig bil återanvänds, eller 409 om den redan är i en aktiv auktion
        int carId;
        Car? existing = await cars.FindByRegNumber(car.RegNumber);
        if (existing is null)
        {
            carId = (await cars.Create(car)).Id;
        }
        else
        {
            if (await auctions.HasActiveAuctionForCar(existing.Id, now))
                return new(CreateAuctionStatus.Conflict, null, "This car is already in an upcoming or ongoing auction.");
            carId = existing.Id;
        }

        Auction created = await auctions.Create(carId, sellerId, auction);
        return new(CreateAuctionStatus.Created, created, null);
    }
}
