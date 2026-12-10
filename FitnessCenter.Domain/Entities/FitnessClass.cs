using FitnessCenter.Domain.Events;
using FitnessCenter.Domain.Interfaces;
using FitnessCenter.Domain.ValueObjects;

namespace FitnessCenter.Domain.Entities;

public class FitnessClass : IEntity
{
    public Guid Id { get; private set; }

    private string _title = string.Empty;
    public string Title
    {
        get => _title;
        private set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Class title cannot be empty.", nameof(Title));
            }
            _title = value.Trim();
        }
    }

    public Guid TrainerId { get; private set; }
    public string TrainerName { get; private set; }
    public ScheduleSlot Schedule { get; private set; }

    private int _capacity;
    public int Capacity
    {
        get => _capacity;
        private set
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(Capacity), "Class capacity must be positive.");
            }
            _capacity = value;
        }
    }

    public bool IsCancelled { get; private set; }
    public string? CancellationReason { get; private set; }

    private readonly List<Guid> _bookedMemberIds = new();
    public IReadOnlyList<Guid> BookedMemberIds => _bookedMemberIds.AsReadOnly();

    public int AvailableSpots => IsCancelled ? 0 : Math.Max(0, Capacity - _bookedMemberIds.Count);
    public bool IsFull => _bookedMemberIds.Count >= Capacity;

    public event EventHandler<ClassCancelledEventArgs>? ClassCancelled;
    public event EventHandler<ClassChangedEventArgs>? ClassChanged;

    public FitnessClass(
        Guid id,
        string title,
        Guid trainerId,
        string trainerName,
        ScheduleSlot schedule,
        int capacity)
    {
        if (trainerId == Guid.Empty)
        {
            throw new ArgumentException("TrainerId cannot be empty.", nameof(trainerId));
        }

        if (string.IsNullOrWhiteSpace(trainerName))
        {
            throw new ArgumentException("Trainer name cannot be empty.", nameof(trainerName));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Title = title;
        TrainerId = trainerId;
        TrainerName = trainerName.Trim();
        Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
        Capacity = capacity;
    }

    public void UpdateDetails(string title, Guid trainerId, string trainerName, ScheduleSlot schedule, int capacity)
    {
        if (IsCancelled)
        {
            throw new InvalidOperationException("Cannot update a cancelled class.");
        }

        if (capacity < _bookedMemberIds.Count)
        {
            throw new InvalidOperationException("New capacity cannot be less than current booked count.");
        }

        bool scheduleChanged = Schedule != schedule || TrainerId != trainerId;

        Title = title;
        TrainerId = trainerId;
        TrainerName = trainerName.Trim();
        Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));
        Capacity = capacity;

        if (scheduleChanged && _bookedMemberIds.Count > 0)
        {
            ClassChanged?.Invoke(this, new ClassChangedEventArgs(
                Id,
                Title,
                $"Updated schedule to {Schedule.StartTime:yyyy-MM-dd HH:mm} with trainer {TrainerName}.",
                _bookedMemberIds.ToList().AsReadOnly()));
        }
    }

    public void AddParticipant(Guid memberId)
    {
        if (IsCancelled)
        {
            throw new InvalidOperationException("Cannot book a cancelled class.");
        }

        if (IsFull)
        {
            throw new InvalidOperationException("Class is already at full capacity.");
        }

        if (_bookedMemberIds.Contains(memberId))
        {
            throw new InvalidOperationException("Member is already booked for this class.");
        }

        _bookedMemberIds.Add(memberId);
    }

    public void RemoveParticipant(Guid memberId)
    {
        _bookedMemberIds.Remove(memberId);
    }

    public void Cancel(string reason)
    {
        if (IsCancelled)
        {
            return;
        }

        IsCancelled = true;
        CancellationReason = string.IsNullOrWhiteSpace(reason) ? "Cancelled by fitness center." : reason.Trim();

        var affectedMembers = _bookedMemberIds.ToList().AsReadOnly();
        ClassCancelled?.Invoke(this, new ClassCancelledEventArgs(
            Id,
            Title,
            Schedule.StartTime,
            CancellationReason,
            affectedMembers));
    }
}
