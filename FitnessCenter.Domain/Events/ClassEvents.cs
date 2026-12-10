namespace FitnessCenter.Domain.Events;

public sealed record ClassCancelledEventArgs(
    Guid ClassId,
    string ClassTitle,
    DateTime ScheduledStart,
    string Reason,
    IReadOnlyList<Guid> AffectedMemberIds);

public sealed record ClassChangedEventArgs(
    Guid ClassId,
    string ClassTitle,
    string ChangeDescription,
    IReadOnlyList<Guid> AffectedMemberIds);
