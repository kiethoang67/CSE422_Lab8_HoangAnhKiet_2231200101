using FitnessCenter.Domain.Entities;
using FitnessCenter.Domain.Legacy;

namespace FitnessCenter.Application.Patterns;

/// <summary>
/// Part 3 (Strategy): Abstracts membership fee calculation so new plans or promotions
/// can be added without modifying existing calculation code (Open/Closed Principle).
/// </summary>
public interface IPricingStrategy
{
    string Name { get; }
    decimal CalculateFee(MembershipPlan plan, int months);
}

public sealed class DurationDiscountPricingStrategy : IPricingStrategy
{
    public string Name => "Standard Duration Discount";

    public decimal CalculateFee(MembershipPlan plan, int months)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (months <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(months), "Duration must be at least 1 month.");
        }

        decimal subtotal = plan.MonthlyFee * months;
        decimal discountRate = MembershipFeeCalculator.GetDiscountRate(months);
        return subtotal * (1m - discountRate);
    }
}

public sealed class HolidayPromoPricingStrategy : IPricingStrategy
{
    private readonly decimal _extraPromoRate;

    public string Name => $"Holiday Promo (+{_extraPromoRate:P0} off)";

    public HolidayPromoPricingStrategy(decimal extraPromoRate = 0.10m)
    {
        if (extraPromoRate < 0 || extraPromoRate >= 1)
        {
            throw new ArgumentOutOfRangeException(nameof(extraPromoRate), "Promo rate must be between 0 and 1.");
        }
        _extraPromoRate = extraPromoRate;
    }

    public decimal CalculateFee(MembershipPlan plan, int months)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (months <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(months), "Duration must be at least 1 month.");
        }

        decimal subtotal = plan.MonthlyFee * months;
        decimal durationDiscount = MembershipFeeCalculator.GetDiscountRate(months);
        decimal afterDuration = subtotal * (1m - durationDiscount);
        return afterDuration * (1m - _extraPromoRate);
    }
}

public interface IPricingService
{
    decimal Calculate(MembershipPlan plan, int months, IPricingStrategy? overrideStrategy = null);
}

public sealed class PricingService : IPricingService
{
    private readonly IPricingStrategy _defaultStrategy;

    public PricingService(IPricingStrategy defaultStrategy)
    {
        _defaultStrategy = defaultStrategy ?? throw new ArgumentNullException(nameof(defaultStrategy));
    }

    public decimal Calculate(MembershipPlan plan, int months, IPricingStrategy? overrideStrategy = null)
    {
        var strategy = overrideStrategy ?? _defaultStrategy;
        return strategy.CalculateFee(plan, months);
    }
}
