namespace SimpleAuctions.DTOs;

public record CreateAuctionDto(int CarId, long StartPrice, long? MinimumBidIncrement,
    DateTimeOffset? StartTime, DateTimeOffset? EndTime);