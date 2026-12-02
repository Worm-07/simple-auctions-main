using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("", async (AuctionRepository repository) => Results.Ok(await repository.GetAll()));
        group.MapGet("/{id:int}", async (int id, AuctionRepository auctions, BidRepository bids) =>
        {
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            var history = await bids.GetByAuction(id);
            bool ended = DateTimeOffset.UtcNow >= auction.EndTime;
            var highest = history.FirstOrDefault();
            return Results.Ok(new
            {
                auction.Id,
                auction.CarId,
                auction.SellerId,
                auction.StartPrice,
                auction.StartTime,
                auction.EndTime,
                ended,
                currentPrice = highest?.Amount,
                winnerId = ended ? highest?.BuyerId : null,
                bids = history
            });
        });
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, AuctionRepository repository) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();
            if (data.CarId <= 0 || data.StartPrice < 0 || data.StartTime.Year < 1000
     || data.EndTime <= data.StartTime || data.EndTime <= DateTimeOffset.UtcNow)
                return Results.BadRequest(new { message = "Valid carId, startPrice, startTime and a later, future endTime are required." });
            var auction = await repository.Create(data.CarId, sellerId.Value, data.StartPrice, data.StartTime, data.EndTime);
            return Results.Created($"/api/auctions/{auction.Id}", auction);
        });
    }
}
