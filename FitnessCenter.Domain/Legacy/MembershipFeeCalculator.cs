namespace FitnessCenter.Domain.Legacy;

public enum MembershipTier
{
    Basic = 1,
    Standard = 2,
    Vip = 3
}

/// <summary>
/// Part 1: Refactored version of the legacy <c>member_mgr</c> class.
/// Fixes naming conventions, magic numbers, encapsulation, decimal precision,
/// input validation, and the compounding discount logic bug.
/// </summary>
public class MembershipFeeCalculator
{
    public const decimal BasicMonthlyFee = 500_000m;
    public const decimal StandardMonthlyFee = 800_000m;
    public const decimal VipMonthlyFee = 1_500_000m;

    public const decimal ThreeToFiveMonthsDiscount = 0.05m;
    public const decimal SixToElevenMonthsDiscount = 0.10m;
    public const decimal TwelveOrMoreMonthsDiscount = 0.15m;

    private readonly List<string> _memberNames = new();

    public IReadOnlyList<string> MemberNames => _memberNames.AsReadOnly();

    public void AddMemberName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Member name cannot be empty.", nameof(name));
        }

        _memberNames.Add(name.Trim());
    }

    public decimal CalculateTotalFee(MembershipTier tier, int months)
    {
        if (months <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(months), "Duration must be at least 1 month.");
        }

        decimal monthlyRate = tier switch
        {
            MembershipTier.Basic => BasicMonthlyFee,
            MembershipTier.Standard => StandardMonthlyFee,
            MembershipTier.Vip => VipMonthlyFee,
            _ => throw new ArgumentOutOfRangeException(nameof(tier), "Unsupported membership tier.")
        };

        decimal subtotal = monthlyRate * months;
        decimal discountRate = GetDiscountRate(months);
        return subtotal * (1m - discountRate);
    }

    public static decimal GetDiscountRate(int months)
    {
        if (months >= 12) return TwelveOrMoreMonthsDiscount;
        if (months >= 6) return SixToElevenMonthsDiscount;
        if (months >= 3) return ThreeToFiveMonthsDiscount;
        return 0m;
    }
}
