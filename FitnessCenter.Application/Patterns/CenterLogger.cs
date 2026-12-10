using System.Collections.Concurrent;

namespace FitnessCenter.Application.Patterns;

/// <summary>
/// Part 3 (Singleton): Shared logger/configuration instance registered as a Singleton via DI.
/// </summary>
public interface IFitnessLogger
{
    Guid InstanceId { get; }
    void Log(string message);
    IReadOnlyList<string> GetLogs();
}

public sealed class CenterLogger : IFitnessLogger
{
    private readonly ConcurrentQueue<string> _logs = new();

    public Guid InstanceId { get; } = Guid.NewGuid();

    public void Log(string message)
    {
        var entry = $"[{DateTime.UtcNow:HH:mm:ss}] {message}";
        _logs.Enqueue(entry);
        while (_logs.Count > 200 && _logs.TryDequeue(out _)) { }
    }

    public IReadOnlyList<string> GetLogs() => _logs.Reverse().ToList().AsReadOnly();
}
