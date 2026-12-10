namespace FitnessCenter.Domain.ValueObjects;

/// <summary>
/// Immutable value object representing a class time window.
/// Implemented as a C# record for value-based equality, immutability, and concise syntax.
/// </summary>
public sealed record ScheduleSlot
{
    public DateTime StartTime { get; }
    public DateTime EndTime { get; }

    public ScheduleSlot(DateTime startTime, DateTime endTime)
    {
        if (endTime <= startTime)
        {
            throw new ArgumentException("Class end time must be after start time.", nameof(endTime));
        }

        StartTime = startTime;
        EndTime = endTime;
    }

    public TimeSpan Duration => EndTime - StartTime;

    public bool OverlapsWith(ScheduleSlot other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return StartTime < other.EndTime && other.StartTime < EndTime;
    }
}
