using SimpleAuctions.DTOs;

namespace SimpleAuctions.Rules;

public record ValidatedAuction(int CarId, long StartPrice, long MinimumBidIncrement,
    DateTimeOffset StartTime, DateTimeOffset EndTime);

public static class AuctionRules
{
    public const long DefaultMinimumBidIncrement = 10;
    public static readonly TimeSpan MinimumDuration = TimeSpan.FromHours(1);
    public static readonly TimeSpan MaximumDuration = TimeSpan.FromDays(7);
    public static readonly TimeSpan StartTimeTolerance = TimeSpan.FromMinutes(1);

    public static (ValidatedAuction? Auction, string? Error) Validate(CreateAuctionDto data, DateTimeOffset now)
    {
        if (data.CarId <= 0)
            return (null, "A valid carId is required.");
        if (data.StartPrice < 1)
            return (null, "StartPrice must be at least 1.");

        long increment = data.MinimumBidIncrement ?? DefaultMinimumBidIncrement;
        if (increment < 1)
            return (null, "MinimumBidIncrement must be at least 1.");

        DateTimeOffset start = data.StartTime ?? now;
        if (start < now - StartTimeTolerance)
            return (null, "StartTime cannot be more than 1 minute in the past.");

        DateTimeOffset end = data.EndTime ?? start + MaximumDuration;
        TimeSpan duration = end - start;
        if (duration < MinimumDuration || duration > MaximumDuration)
            return (null, "EndTime must be between 1 hour and 7 days after StartTime.");

        return (new ValidatedAuction(data.CarId, data.StartPrice, increment,
            start.ToUniversalTime(), end.ToUniversalTime()), null);
    }
}
