namespace SimpleAuctions.DTOs;

public record CreateAuctionDto(CreateCarDto? Car, string? Description, long StartPrice,
    long? MinimumBidIncrement, DateTimeOffset? StartTime, DateTimeOffset? EndTime);
