using FitnessCenter.Application.Patterns;
using FitnessCenter.Application.Repositories;
using FitnessCenter.Domain.Entities;

namespace FitnessCenter.Application.Services;

public interface IBookingService
{
    IReadOnlyList<Booking> GetAll();
    IReadOnlyList<Booking> GetByMember(Guid memberId);
    int GetMonthlyCountedBookings(Guid memberId, int year, int month);
    ServiceResult<Booking> BookClass(Guid memberId, Guid classId);
    ServiceResult CancelBooking(Guid bookingId);
    ServiceResult CancelClass(Guid classId, string reason);
}

public sealed class BookingService : IBookingService
{
    private readonly IRepository<Booking> _bookingRepository;
    private readonly IRepository<Member> _memberRepository;
    private readonly IRepository<FitnessClass> _classRepository;
    private readonly IClassNotificationSubject _notificationSubject;
    private readonly IFitnessLogger _logger;
    private readonly CachedFitnessClassService? _cachedClassService;

    public BookingService(
        IRepository<Booking> bookingRepository,
        IRepository<Member> memberRepository,
        IRepository<FitnessClass> classRepository,
        IClassNotificationSubject notificationSubject,
        IFitnessLogger logger,
        IFitnessClassService? fitnessClassService = null)
    {
        _bookingRepository = bookingRepository;
        _memberRepository = memberRepository;
        _classRepository = classRepository;
        _notificationSubject = notificationSubject;
        _logger = logger;
        _cachedClassService = fitnessClassService as CachedFitnessClassService;
    }

    public IReadOnlyList<Booking> GetAll() =>
        _bookingRepository.GetAll().OrderByDescending(b => b.BookedAt).ToList().AsReadOnly();

    public IReadOnlyList<Booking> GetByMember(Guid memberId) =>
        _bookingRepository.Find(b => b.MemberId == memberId)
            .OrderByDescending(b => b.BookedAt)
            .ToList()
            .AsReadOnly();

    public int GetMonthlyCountedBookings(Guid memberId, int year, int month)
    {
        var memberBookings = _bookingRepository.Find(b => b.MemberId == memberId && b.CountsTowardPlanLimit);
        int count = 0;

        foreach (var booking in memberBookings)
        {
            var fitnessClass = _classRepository.GetById(booking.ClassId);
            if (fitnessClass is not null &&
                fitnessClass.Schedule.StartTime.Year == year &&
                fitnessClass.Schedule.StartTime.Month == month)
            {
                count++;
            }
        }

        return count;
    }

    public ServiceResult<Booking> BookClass(Guid memberId, Guid classId)
    {
        var member = _memberRepository.GetById(memberId);
        if (member is null)
        {
            return ServiceResult<Booking>.Fail("Member not found.");
        }

        var targetClass = _classRepository.GetById(classId);
        if (targetClass is null)
        {
            return ServiceResult<Booking>.Fail("Fitness class not found.");
        }

        // Rule 1: Membership must be active at the class date
        if (!member.IsMembershipActive(targetClass.Schedule.StartTime.Date) || member.ActivePlan is null)
        {
            return ServiceResult<Booking>.Fail($"Member '{member.FullName}' does not have an active membership on {targetClass.Schedule.StartTime:yyyy-MM-dd}.");
        }

        // Rule 2: Class must not be cancelled or full
        if (targetClass.IsCancelled)
        {
            return ServiceResult<Booking>.Fail($"Class '{targetClass.Title}' has been cancelled.");
        }

        if (targetClass.IsFull)
        {
            return ServiceResult<Booking>.Fail($"Class '{targetClass.Title}' is already full.");
        }

        if (targetClass.BookedMemberIds.Contains(memberId))
        {
            return ServiceResult<Booking>.Fail($"Member '{member.FullName}' is already booked for '{targetClass.Title}'.");
        }

        // Rule 3: Plan monthly class limit must not be reached
        int currentMonthBookings = GetMonthlyCountedBookings(
            memberId,
            targetClass.Schedule.StartTime.Year,
            targetClass.Schedule.StartTime.Month);

        if (member.ActivePlan.HasReachedClassLimit(currentMonthBookings))
        {
            return ServiceResult<Booking>.Fail(
                $"Plan limit reached: {member.ActivePlan.Name} allows at most {member.ActivePlan.MaxClassesPerMonth} classes per month.");
        }

        // Rule 4: Schedule must not overlap another confirmed booking
        var confirmedBookings = _bookingRepository.Find(b => b.MemberId == memberId && b.Status == BookingStatus.Confirmed);
        foreach (var existingBooking in confirmedBookings)
        {
            var existingClass = _classRepository.GetById(existingBooking.ClassId);
            if (existingClass is not null && existingClass.Schedule.OverlapsWith(targetClass.Schedule))
            {
                return ServiceResult<Booking>.Fail(
                    $"Schedule overlap: '{targetClass.Title}' overlaps with '{existingClass.Title}' ({existingClass.Schedule.StartTime:HH:mm}-{existingClass.Schedule.EndTime:HH:mm}).");
            }
        }

        targetClass.AddParticipant(memberId);
        var booking = new Booking(Guid.NewGuid(), memberId, classId);

        _bookingRepository.Add(booking);
        _classRepository.Update(targetClass);
        _cachedClassService?.InvalidateCache();

        _logger.Log($"Member {member.MemberCode} booked class '{targetClass.Title}'.");
        return ServiceResult<Booking>.Ok(booking, $"Successfully booked '{targetClass.Title}' for {member.FullName}.");
    }

    public ServiceResult CancelBooking(Guid bookingId)
    {
        var booking = _bookingRepository.GetById(bookingId);
        if (booking is null)
        {
            return ServiceResult.Fail("Booking not found.");
        }

        if (booking.Status != BookingStatus.Confirmed)
        {
            return ServiceResult.Fail("Booking is already cancelled.");
        }

        booking.CancelByMember();
        _bookingRepository.Update(booking);

        var fitnessClass = _classRepository.GetById(booking.ClassId);
        if (fitnessClass is not null)
        {
            fitnessClass.RemoveParticipant(booking.MemberId);
            _classRepository.Update(fitnessClass);
            _cachedClassService?.InvalidateCache();
        }

        _logger.Log($"Booking {bookingId} was cancelled by member.");
        return ServiceResult.Ok("Booking cancelled successfully.");
    }

    public ServiceResult CancelClass(Guid classId, string reason)
    {
        var fitnessClass = _classRepository.GetById(classId);
        if (fitnessClass is null)
        {
            return ServiceResult.Fail("Fitness class not found.");
        }

        if (fitnessClass.IsCancelled)
        {
            return ServiceResult.Fail("Class is already cancelled.");
        }

        EventHandler<Domain.Events.ClassCancelledEventArgs>? handler = null;
        handler = (_, args) =>
        {
            var affectedMembers = args.AffectedMemberIds
                .Select(mid => _memberRepository.GetById(mid))
                .Where(m => m is not null)
                .Cast<Member>()
                .ToList();

            if (affectedMembers.Count > 0)
            {
                _notificationSubject.NotifyAll(
                    affectedMembers,
                    $"Class Cancelled: {args.ClassTitle}",
                    $"Your class on {args.ScheduledStart:yyyy-MM-dd HH:mm} was cancelled. Reason: {args.Reason}");
            }
        };

        fitnessClass.ClassCancelled += handler;
        try
        {
            fitnessClass.Cancel(reason);
            _classRepository.Update(fitnessClass);

            // Business rule: cancelled class is NOT counted toward the member's plan limit
            var classBookings = _bookingRepository.Find(b => b.ClassId == classId && b.Status == BookingStatus.Confirmed);
            foreach (var booking in classBookings)
            {
                booking.MarkCancelledByClass();
                _bookingRepository.Update(booking);
            }

            _cachedClassService?.InvalidateCache();
            _logger.Log($"Cancelled class '{fitnessClass.Title}'. {classBookings.Count} booking(s) exempted from plan limit.");
            return ServiceResult.Ok($"Class '{fitnessClass.Title}' cancelled. {classBookings.Count} booked member(s) notified.");
        }
        finally
        {
            fitnessClass.ClassCancelled -= handler;
        }
    }
}
