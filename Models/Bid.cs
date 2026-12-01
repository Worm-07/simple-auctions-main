namespace SimpleAuctions.Models;

public record Bid(int Id, long Amount, DateTimeOffset BidTime, int BuyerId, int AuctionId);