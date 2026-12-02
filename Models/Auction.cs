namespace SimpleAuctions.Models;

public record Auction(int Id, int CarId, int SellerId, long StartPrice, long? CurrentBid,
    DateTimeOffset StartTime, DateTimeOffset EndTime);