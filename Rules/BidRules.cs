namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(long amount, long startPrice)
    {
        if (amount < startPrice)
            return "Bid must be at least the start price";
        return null;
    }
    public static string? ValidateIncrement(long amount, long currentbid, long minimumBidIncrement)
    {
        if (amount < currentbid + minimumBidIncrement)
            return "Your bid must exceed the current bid by at least the minimum increment";
        return null;
    }

    public static bool IsOpen(DateTimeOffset startTime, DateTimeOffset endTime, DateTimeOffset now)
    {
        if (now >= startTime && now < endTime)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    public static bool IsSeller(int buyerId, int sellerId)
    {
        return buyerId == sellerId;
    }

    public static bool IsLeadingBidder(int buyerId, int? leadingBidderId)
    {
        return buyerId == leadingBidderId;
    }

    public static bool IsValidAmount(long amount)
    {
        if (amount >= 1 && amount <= 10_000_000)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    public static DateTimeOffset GetNewEndTime(DateTimeOffset endTime, DateTimeOffset bidTime)
    {
        if (bidTime >= endTime.AddSeconds(-60) && bidTime < endTime)
        {
            return endTime.AddSeconds(60);
        }
        else
        {
            return endTime;
        }
    }
}