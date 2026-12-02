namespace SimpleAuctions.DTOs;

public record CreateAuctionDto(int CarId, long StartPrice, DateTimeOffset StartTime, DateTimeOffset EndTime);