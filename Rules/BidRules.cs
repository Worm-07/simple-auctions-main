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
        if (amount <= currentbid + minimumBidIncrement)
            return "Your bid must exceed the current bid by at least the minimum increment";
        return null;
    }
}