using SimpleAuctions.DTOs;
using SimpleAuctions.Repositories;

namespace SimpleAuctions.Endpoints;

public static class BidEndpoints
{
    public static void MapBidEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/auctions/{id:int}/bids");
        group.MapGet("", async (int id, AuctionRepository auctions, BidRepository bids) =>
        {
            if (await auctions.GetById(id) is null) return Results.NotFound();
            return Results.Ok(await bids.GetByAuction(id));
        });
        group.MapPost("", async (int id, CreateBidDto data, HttpContext context, BidRepository repository) =>
        {
            int? buyerId = context.Session.GetInt32("UserId");
            if (buyerId is null) return Results.Unauthorized();
            var result = await repository.Create(id, data.Amount, buyerId.Value);
            return result.Status switch
            {
                404 => Results.NotFound(),
                403 => Results.Json(new { message = result.Error }, statusCode: 403),
                400 => Results.BadRequest(new { message = result.Error }),
                _ => Results.Created($"/api/auctions/{id}/bids", result.Bid)
            };
        });
    }
}
