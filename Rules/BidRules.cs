namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(long amount, long startPrice)
    {
        if (amount < startPrice)
            return "Bid must be at least the start price";
        return null;
    }
}
