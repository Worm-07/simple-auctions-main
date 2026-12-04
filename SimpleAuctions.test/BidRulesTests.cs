using SimpleAuctions.Rules;

namespace SimpleAuctions.Tests;

public class BidRulesTests
{
    // Belopp med högst två decimaler ska godkännas
    public static TheoryData<decimal> ValidAmounts => new()
    {
        100m,
        100.5m,
        100.55m,
        0.01m,
        100.500m
    };

    // Belopp med tre decimaler eller fler ska avvisas
    public static TheoryData<decimal> InvalidAmounts => new()
    {
        100.555m,
        0.001m,
        99.999m
    };

    // Belopp som godkänns idag men som troligen borde avvisas
    public static TheoryData<decimal> ZeroAndNegativeAmounts => new()
    {
        0m,
        -100m
    };

    [Theory]
    [MemberData(nameof(ValidAmounts))]
    public void Validate_ReturnsNull_WhenAmountHasAtMostTwoDecimals(decimal amount)
    {
        var result = BidRules.Validate(amount);

        Assert.Null(result);
    }

    [Theory]
    [MemberData(nameof(InvalidAmounts))]
    public void Validate_ReturnsError_WhenAmountHasMoreThanTwoDecimals(decimal amount)
    {
        var result = BidRules.Validate(amount);

        Assert.Equal("Amount must have at most two decimal places.", result);
    }

    [Theory]
    [MemberData(nameof(ZeroAndNegativeAmounts))]
    public void Validate_AcceptsZeroAndNegativeAmounts_CurrentBehavior(decimal amount)
    {
        // Observation: regeln kontrollerar bara decimaler, inte att beloppet är positivt
        var result = BidRules.Validate(amount);

        Assert.Null(result);
    }
}