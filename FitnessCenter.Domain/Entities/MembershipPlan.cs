using FitnessCenter.Domain.Interfaces;
using FitnessCenter.Domain.Legacy;

namespace FitnessCenter.Domain.Entities;

public abstract class MembershipPlan : IEntity
{
    public Guid Id { get; protected set; }
    public MembershipTier Tier { get; protected set; }
    public string Name { get; protected set; }
    public decimal MonthlyFee { get; protected set; }
    public int? MaxClassesPerMonth { get; protected set; }

    protected MembershipPlan(
        Guid id,
        MembershipTier tier,
        string name,
        decimal monthlyFee,
        int? maxClassesPerMonth)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Plan name cannot be empty.", nameof(name));
        }

        if (monthlyFee <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlyFee), "Monthly fee must be positive.");
        }

        if (maxClassesPerMonth is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxClassesPerMonth), "Max classes must be positive or null for unlimited.");
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Tier = tier;
        Name = name.Trim();
        MonthlyFee = monthlyFee;
        MaxClassesPerMonth = maxClassesPerMonth;
    }

    public virtual bool HasReachedClassLimit(int currentMonthCountedBookings)
    {
        return MaxClassesPerMonth.HasValue && currentMonthCountedBookings >= MaxClassesPerMonth.Value;
    }

    public abstract string GetBenefitsSummary();
}

public sealed class BasicPlan : MembershipPlan
{
    public BasicPlan()
        : base(Guid.NewGuid(), MembershipTier.Basic, "Basic", MembershipFeeCalculator.BasicMonthlyFee, 8)
    {
    }

    public override string GetBenefitsSummary() => "Access to gym floor and up to 8 group classes per month.";
}

public sealed class StandardPlan : MembershipPlan
{
    public StandardPlan()
        : base(Guid.NewGuid(), MembershipTier.Standard, "Standard", MembershipFeeCalculator.StandardMonthlyFee, 16)
    {
    }

    public override string GetBenefitsSummary() => "Access to gym floor, sauna, and up to 16 group classes per month.";
}

public sealed class VipPlan : MembershipPlan
{
    public VipPlan()
        : base(Guid.NewGuid(), MembershipTier.Vip, "VIP", MembershipFeeCalculator.VipMonthlyFee, null)
    {
    }

    public override bool HasReachedClassLimit(int currentMonthCountedBookings) => false;

    public override string GetBenefitsSummary() => "All-access pass with unlimited group classes and priority booking.";
}
