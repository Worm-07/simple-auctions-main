using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;
using SimpleAuctions.Services;

namespace SimpleAuctions.Endpoints;

public static class AuctionEndpoints
{
    public static void MapAuctionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions");
        group.MapGet("", async (AuctionRepository repository) => Results.Ok(await repository.GetAll()));
        group.MapGet("/{id:int}", async (int id, AuctionRepository auctions, BidRepository bids,
            CarRepository cars, TimeProvider clock) =>
        {
            var auction = await auctions.GetById(id);
            if (auction is null) return Results.NotFound();
            var car = await cars.GetById(auction.CarId);
            var history = await bids.GetByAuction(id);
            bool ended = clock.GetUtcNow() >= auction.EndTime;
            var highest = history.FirstOrDefault();
            return Results.Ok(new
            {
                auction.Id,
                title = car?.Title,
                car,
                auction.Description,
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
        group.MapPost("", async (CreateAuctionDto data, HttpContext context, AuctionCreationService service) =>
        {
            int? sellerId = context.Session.GetInt32("UserId");
            if (sellerId is null) return Results.Unauthorized();
            var result = await service.Create(data, sellerId.Value);
            return result.Status switch
            {
                CreateAuctionStatus.Created => Results.Created($"/api/auctions/{result.Auction!.Id}", result.Auction),
                CreateAuctionStatus.Conflict => Results.Conflict(new { message = result.Error }),
                _ => Results.BadRequest(new { message = result.Error })
            };
        });
    }
}
