using SimpleAuctions.Models;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Repositories;

public interface IAuctionRepository
{
    Task<bool> HasActiveAuctionForCar(int carId, DateTimeOffset now);
    Task<Auction> Create(int carId, int sellerId, ValidatedAuction auction);
}
