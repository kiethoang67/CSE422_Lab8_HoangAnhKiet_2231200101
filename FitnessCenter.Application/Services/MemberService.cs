using FitnessCenter.Application.Patterns;
using FitnessCenter.Application.Repositories;
using FitnessCenter.Domain.Entities;
using FitnessCenter.Domain.Legacy;

namespace FitnessCenter.Application.Services;

public interface IMemberService
{
    IReadOnlyList<Member> GetAll();
    IReadOnlyList<Member> Search(string? query);
    Member? GetById(Guid id);
    ServiceResult<Member> Create(string memberCode, string fullName, string email, string phoneNumber, MembershipTier tier, int durationMonths, string paymentMethod = "Card");
    ServiceResult<Member> Update(Guid id, string fullName, string email, string phoneNumber, MembershipTier? newTier = null, int? additionalMonths = null);
    ServiceResult Delete(Guid id);
    IReadOnlyList<Payment> GetPaymentsForMember(Guid memberId);
}

public sealed class MemberService : IMemberService
{
    private readonly IRepository<Member> _memberRepository;
    private readonly IRepository<Payment> _paymentRepository;
    private readonly IPlanFactoryResolver _planFactoryResolver;
    private readonly IPricingService _pricingService;
    private readonly IFitnessLogger _logger;

    public MemberService(
        IRepository<Member> memberRepository,
        IRepository<Payment> paymentRepository,
        IPlanFactoryResolver planFactoryResolver,
        IPricingService pricingService,
        IFitnessLogger logger)
    {
        _memberRepository = memberRepository;
        _paymentRepository = paymentRepository;
        _planFactoryResolver = planFactoryResolver;
        _pricingService = pricingService;
        _logger = logger;
    }

    public IReadOnlyList<Member> GetAll() =>
        _memberRepository.GetAll().OrderBy(m => m.MemberCode).ToList().AsReadOnly();

    public IReadOnlyList<Member> Search(string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return GetAll();
        }

        string term = query.Trim();
        return _memberRepository.Find(m =>
                m.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                m.MemberCode.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.MemberCode)
            .ToList()
            .AsReadOnly();
    }

    public Member? GetById(Guid id) => _memberRepository.GetById(id);

    public IReadOnlyList<Payment> GetPaymentsForMember(Guid memberId) =>
        _paymentRepository.Find(p => p.MemberId == memberId)
            .OrderByDescending(p => p.CreatedAt)
            .ToList()
            .AsReadOnly();

    public ServiceResult<Member> Create(
        string memberCode,
        string fullName,
        string email,
        string phoneNumber,
        MembershipTier tier,
        int durationMonths,
        string paymentMethod = "Card")
    {
        if (durationMonths <= 0)
        {
            return ServiceResult<Member>.Fail("Membership duration must be at least 1 month.");
        }

        string normalizedCode = (memberCode ?? string.Empty).Trim().ToUpperInvariant();
        if (_memberRepository.Find(m => m.MemberCode == normalizedCode).Any())
        {
            return ServiceResult<Member>.Fail($"Member code '{normalizedCode}' already exists.");
        }

        try
        {
            var plan = _planFactoryResolver.CreatePlan(tier);
            var startDate = DateTime.UtcNow.Date;
            var endDate = startDate.AddMonths(durationMonths);

            var member = new Member(
                Guid.NewGuid(),
                normalizedCode,
                fullName,
                email,
                phoneNumber,
                plan,
                startDate,
                endDate);

            decimal totalFee = _pricingService.Calculate(plan, durationMonths);
            var payment = new Payment(Guid.NewGuid(), member.Id, totalFee, paymentMethod);
            payment.MarkCompleted();

            _memberRepository.Add(member);
            _paymentRepository.Add(payment);

            _logger.Log($"Registered member {member.MemberCode} ({member.FullName}) on {plan.Name} plan for {durationMonths} month(s). Fee: {totalFee:N0} VND.");
            return ServiceResult<Member>.Ok(member, $"Member created. Total fee paid: {totalFee:N0} VND.");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ServiceResult<Member>.Fail(ex.Message);
        }
    }

    public ServiceResult<Member> Update(
        Guid id,
        string fullName,
        string email,
        string phoneNumber,
        MembershipTier? newTier = null,
        int? additionalMonths = null)
    {
        var member = _memberRepository.GetById(id);
        if (member is null)
        {
            return ServiceResult<Member>.Fail("Member not found.");
        }

        try
        {
            member.UpdateProfile(fullName, email, phoneNumber);

            if (newTier.HasValue && additionalMonths is > 0)
            {
                var plan = _planFactoryResolver.CreatePlan(newTier.Value);
                var start = DateTime.UtcNow.Date;
                var end = start.AddMonths(additionalMonths.Value);
                member.AssignPlan(plan, start, end);

                decimal fee = _pricingService.Calculate(plan, additionalMonths.Value);
                var payment = new Payment(Guid.NewGuid(), member.Id, fee, "Card");
                payment.MarkCompleted();
                _paymentRepository.Add(payment);
            }

            _memberRepository.Update(member);
            _logger.Log($"Updated member {member.MemberCode} ({member.FullName}).");
            return ServiceResult<Member>.Ok(member, "Member updated successfully.");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ServiceResult<Member>.Fail(ex.Message);
        }
    }

    public ServiceResult Delete(Guid id)
    {
        if (!_memberRepository.Delete(id))
        {
            return ServiceResult.Fail("Member not found.");
        }

        _logger.Log($"Deleted member with Id {id}.");
        return ServiceResult.Ok("Member deleted successfully.");
    }
}
