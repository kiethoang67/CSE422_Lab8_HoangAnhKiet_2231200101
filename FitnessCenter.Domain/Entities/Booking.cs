using FitnessCenter.Domain.Interfaces;

namespace FitnessCenter.Domain.Entities;

public enum BookingStatus
{
    Confirmed = 1,
    CancelledByMember = 2,
    CancelledByClass = 3
}

public class Booking : IEntity
{
    public Guid Id { get; private set; }
    public Guid MemberId { get; private set; }
    public Guid ClassId { get; private set; }
    public DateTime BookedAt { get; private set; }
    public BookingStatus Status { get; private set; }

    /// <summary>
    /// Business rule: When a class is cancelled, the class is NOT counted toward the plan limit.
    /// </summary>
    public bool CountsTowardPlanLimit => Status == BookingStatus.Confirmed;

    public Booking(Guid id, Guid memberId, Guid classId, DateTime? bookedAt = null)
    {
        if (memberId == Guid.Empty) throw new ArgumentException("MemberId is required.", nameof(memberId));
        if (classId == Guid.Empty) throw new ArgumentException("ClassId is required.", nameof(classId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        MemberId = memberId;
        ClassId = classId;
        BookedAt = bookedAt ?? DateTime.UtcNow;
        Status = BookingStatus.Confirmed;
    }

    public void CancelByMember()
    {
        if (Status != BookingStatus.Confirmed)
        {
            throw new InvalidOperationException("Only confirmed bookings can be cancelled.");
        }
        Status = BookingStatus.CancelledByMember;
    }

    public void MarkCancelledByClass()
    {
        if (Status == BookingStatus.Confirmed)
        {
            Status = BookingStatus.CancelledByClass;
        }
    }
}
