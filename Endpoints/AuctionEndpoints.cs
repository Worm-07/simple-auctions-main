using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;
using SimpleAuctions.Rules;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("", async (AuctionRepository repository) => Results.Ok(await repository.GetAll()));
        group.MapGet("/{id:int}", async (int id, AuctionRepository auctions, BidRepository bids, TimeProvider clock) =>
        {
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            var history = await bids.GetByAuction(id);
            bool ended = clock.GetUtcNow() >= auction.EndTime;
            var highest = history.FirstOrDefault();
            return Results.Ok(new
            {
                auction.Id,
                auction.CarId,
                auction.SellerId,
                auction.StartPrice,
                auction.MinimumBidIncrement,
                auction.StartTime,
                auction.EndTime,
                ended,
                currentPrice = highest?.Amount,
                winnerId = ended ? highest?.BuyerId : null,
                bids = history
            });
        });
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, AuctionRepository repository, TimeProvider clock) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();
            var (validated, error) = AuctionRules.Validate(data, clock.GetUtcNow());
            if (validated is null) return Results.BadRequest(new { message = error });
            var auction = await repository.Create(validated.CarId, sellerId.Value, validated.StartPrice,
                validated.MinimumBidIncrement, validated.StartTime, validated.EndTime);
            return Results.Created($"/api/auctions/{auction.Id}", auction);
        });
    }
}
