using SimpleAuctions.DTOs;

namespace SimpleAuctions.Rules;

public record ValidatedAuction(string? Description, long StartPrice, long MinimumBidIncrement,
    DateTimeOffset StartTime, DateTimeOffset EndTime);

public static class AuctionRules
{
    public const long DefaultMinimumBidIncrement = 10;
    public const long MaxAmount = 10_000_000;
    public const int MaxDescriptionLength = 2000;
    public static readonly TimeSpan MinimumDuration = TimeSpan.FromHours(1);
    public static readonly TimeSpan MaximumDuration = TimeSpan.FromDays(7);
    public static readonly TimeSpan StartTimeTolerance = TimeSpan.FromMinutes(1);

    public static (ValidatedAuction? Auction, string? Error) Validate(CreateAuctionDto data, DateTimeOffset now)
    {
        if (data.StartPrice < 1 || data.StartPrice > MaxAmount)
            return (null, "StartPrice must be between 1 and 10000000.");

        long increment = data.MinimumBidIncrement ?? DefaultMinimumBidIncrement;
        if (increment < 1 || increment > MaxAmount)
            return (null, "MinimumBidIncrement must be between 1 and 10000000.");

        DateTimeOffset start = data.StartTime ?? now;
        if (start < now - StartTimeTolerance)
            return (null, "StartTime cannot be more than 1 minute in the past.");

        DateTimeOffset end = data.EndTime ?? start + MaximumDuration;
        TimeSpan duration = end - start;
        if (duration < MinimumDuration || duration > MaximumDuration)
            return (null, "EndTime must be between 1 hour and 7 days after StartTime.");

        string? description = data.Description;

        // Cykel 11, beskrivningen är valfri och högst 2000 tecken
        description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (description is not null && description.Length > MaxDescriptionLength)
            return (null, "Description can be at most 2000 characters.");

        return (new ValidatedAuction(description, data.StartPrice, increment,
            start.ToUniversalTime(), end.ToUniversalTime()), null);
    }
}
