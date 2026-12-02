namespace SimpleAuctions.Rules;

public static class BidRules
{
    public static string? Validate(long amount)
    {
        if (amount <= 0)
            return "Amount must be greater than zero.";
        return null;
    }
}
