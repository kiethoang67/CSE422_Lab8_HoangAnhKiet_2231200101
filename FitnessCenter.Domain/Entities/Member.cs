namespace FitnessCenter.Domain.Entities;

public class Member : Person
{
    private string _memberCode = string.Empty;
    public string MemberCode
    {
        get => _memberCode;
        private set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Member code cannot be empty.", nameof(MemberCode));
            }
            _memberCode = value.Trim().ToUpperInvariant();
        }
    }

    public MembershipPlan? ActivePlan { get; private set; }
    public DateTime? MembershipStartDate { get; private set; }
    public DateTime? MembershipEndDate { get; private set; }

    public Member(
        Guid id,
        string memberCode,
        string fullName,
        string email,
        string phoneNumber,
        MembershipPlan? activePlan = null,
        DateTime? membershipStartDate = null,
        DateTime? membershipEndDate = null)
        : base(id, fullName, email, phoneNumber)
    {
        MemberCode = memberCode;

        if (activePlan is not null)
        {
            var start = membershipStartDate ?? DateTime.UtcNow.Date;
            var end = membershipEndDate ?? start.AddMonths(1);
            AssignPlan(activePlan, start, end);
        }
    }

    public void UpdateProfile(string fullName, string email, string phoneNumber)
    {
        FullName = fullName;
        Email = email;
        PhoneNumber = phoneNumber;
    }

    public void AssignPlan(MembershipPlan plan, DateTime startDate, DateTime endDate)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (endDate <= startDate)
        {
            throw new ArgumentException("Membership end date must be after start date.", nameof(endDate));
        }

        ActivePlan = plan;
        MembershipStartDate = startDate;
        MembershipEndDate = endDate;
    }

    public bool IsMembershipActive(DateTime asOf)
    {
        return ActivePlan is not null
            && MembershipStartDate.HasValue
            && MembershipEndDate.HasValue
            && asOf >= MembershipStartDate.Value
            && asOf <= MembershipEndDate.Value;
    }

    public override string GetRoleSummary()
    {
        var planName = ActivePlan?.Name ?? "No Active Plan";
        return $"Member [{MemberCode}] {FullName} - Plan: {planName}";
    }
}
