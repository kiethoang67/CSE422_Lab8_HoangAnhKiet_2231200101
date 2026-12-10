using System.Collections.Concurrent;
using FitnessCenter.Domain.Interfaces;

namespace FitnessCenter.Application.Patterns;

public sealed record NotificationLogEntry(
    string Channel,
    string RecipientName,
    string Destination,
    string Subject,
    string Message,
    DateTime SentAtUtc);

/// <summary>
/// Part 3 (Observer): Observer interface for class change and cancellation notifications.
/// </summary>
public interface IClassNotificationObserver
{
    string Channel { get; }
    void Notify(INotifiable recipient, string subject, string message);
}

public interface INotificationLogStore
{
    IReadOnlyList<NotificationLogEntry> GetRecentNotifications();
}

public sealed class InMemoryNotificationLogStore : INotificationLogStore
{
    private readonly ConcurrentQueue<NotificationLogEntry> _entries = new();

    public void Add(NotificationLogEntry entry)
    {
        _entries.Enqueue(entry);
        while (_entries.Count > 100 && _entries.TryDequeue(out _)) { }
    }

    public IReadOnlyList<NotificationLogEntry> GetRecentNotifications() =>
        _entries.Reverse().ToList().AsReadOnly();
}

public sealed class EmailNotificationObserver : IClassNotificationObserver
{
    private readonly IFitnessLogger _logger;
    private readonly InMemoryNotificationLogStore _store;

    public string Channel => "Email";

    public EmailNotificationObserver(IFitnessLogger logger, InMemoryNotificationLogStore store)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public void Notify(INotifiable recipient, string subject, string message)
    {
        _logger.Log($"[EMAIL -> {recipient.Email}] {subject}: {message}");
        _store.Add(new NotificationLogEntry(Channel, recipient.DisplayName, recipient.Email, subject, message, DateTime.UtcNow));
    }
}

public sealed class SmsNotificationObserver : IClassNotificationObserver
{
    private readonly IFitnessLogger _logger;
    private readonly InMemoryNotificationLogStore _store;

    public string Channel => "SMS";

    public SmsNotificationObserver(IFitnessLogger logger, InMemoryNotificationLogStore store)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public void Notify(INotifiable recipient, string subject, string message)
    {
        _logger.Log($"[SMS -> {recipient.PhoneNumber}] {subject}: {message}");
        _store.Add(new NotificationLogEntry(Channel, recipient.DisplayName, recipient.PhoneNumber, subject, message, DateTime.UtcNow));
    }
}

public sealed class PushNotificationObserver : IClassNotificationObserver
{
    private readonly IFitnessLogger _logger;
    private readonly InMemoryNotificationLogStore _store;

    public string Channel => "Push";

    public PushNotificationObserver(IFitnessLogger logger, InMemoryNotificationLogStore store)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public void Notify(INotifiable recipient, string subject, string message)
    {
        _logger.Log($"[PUSH -> {recipient.DisplayName}] {subject}: {message}");
        _store.Add(new NotificationLogEntry(Channel, recipient.DisplayName, recipient.DisplayName, subject, message, DateTime.UtcNow));
    }
}

public interface IClassNotificationSubject
{
    void Attach(IClassNotificationObserver observer);
    void Detach(IClassNotificationObserver observer);
    void NotifyAll(IEnumerable<INotifiable> recipients, string subject, string message);
}

public sealed class ClassNotificationPublisher : IClassNotificationSubject
{
    private readonly List<IClassNotificationObserver> _observers;

    public ClassNotificationPublisher(IEnumerable<IClassNotificationObserver> observers)
    {
        _observers = observers?.ToList() ?? new List<IClassNotificationObserver>();
    }

    public void Attach(IClassNotificationObserver observer)
    {
        ArgumentNullException.ThrowIfNull(observer);
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
        }
    }

    public void Detach(IClassNotificationObserver observer)
    {
        _observers.Remove(observer);
    }

    public void NotifyAll(IEnumerable<INotifiable> recipients, string subject, string message)
    {
        var recipientList = recipients.ToList();
        foreach (var recipient in recipientList)
        {
            foreach (var observer in _observers)
            {
                observer.Notify(recipient, subject, message);
            }
        }
    }
}
