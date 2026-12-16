namespace SimpleAuctions.Models;

public record Auction(int Id, int CarId, int SellerId, long StartPrice, long MinimumBidIncrement,
    long? CurrentBid, DateTimeOffset StartTime, DateTimeOffset EndTime, string? Description);
