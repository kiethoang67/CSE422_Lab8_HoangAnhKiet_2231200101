using FitnessCenter.Domain.Entities;
using FitnessCenter.Domain.Legacy;

namespace FitnessCenter.Application.Patterns;

/// <summary>
/// Part 3 (Factory Method): Declares the factory method for creating MembershipPlan objects.
/// </summary>
public abstract class MembershipPlanFactory
{
    public abstract MembershipTier SupportedTier { get; }
    public abstract MembershipPlan CreatePlan();
}

public sealed class BasicPlanFactory : MembershipPlanFactory
{
    public override MembershipTier SupportedTier => MembershipTier.Basic;
    public override MembershipPlan CreatePlan() => new BasicPlan();
}

public sealed class StandardPlanFactory : MembershipPlanFactory
{
    public override MembershipTier SupportedTier => MembershipTier.Standard;
    public override MembershipPlan CreatePlan() => new StandardPlan();
}

public sealed class VipPlanFactory : MembershipPlanFactory
{
    public override MembershipTier SupportedTier => MembershipTier.Vip;
    public override MembershipPlan CreatePlan() => new VipPlan();
}

public interface IPlanFactoryResolver
{
    MembershipPlan CreatePlan(MembershipTier tier);
}

public sealed class PlanFactoryResolver : IPlanFactoryResolver
{
    private readonly IReadOnlyDictionary<MembershipTier, MembershipPlanFactory> _factories;

    public PlanFactoryResolver(IEnumerable<MembershipPlanFactory> factories)
    {
        ArgumentNullException.ThrowIfNull(factories);
        _factories = factories.ToDictionary(f => f.SupportedTier, f => f);
    }

    public MembershipPlan CreatePlan(MembershipTier tier)
    {
        if (!_factories.TryGetValue(tier, out var factory))
        {
            throw new ArgumentOutOfRangeException(nameof(tier), $"No factory registered for tier '{tier}'.");
        }
        return factory.CreatePlan();
    }
}
