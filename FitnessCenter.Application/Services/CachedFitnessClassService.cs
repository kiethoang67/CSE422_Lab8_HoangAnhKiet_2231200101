using FitnessCenter.Application.Patterns;
using FitnessCenter.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace FitnessCenter.Application.Services;

/// <summary>
/// Part 4 (Decorator Pattern): Adds caching to class queries without modifying FitnessClassService.
/// </summary>
public sealed class CachedFitnessClassService : IFitnessClassService
{
    private readonly IFitnessClassService _inner;
    private readonly IMemoryCache _cache;
    private readonly IFitnessLogger _logger;
    private readonly TimeSpan _cacheDuration = TimeSpan.FromMinutes(2);
    private int _cacheVersion = 1;

    public CachedFitnessClassService(
        IFitnessClassService inner,
        IMemoryCache cache,
        IFitnessLogger logger)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public IReadOnlyList<FitnessClass> GetAll()
    {
        string key = $"classes:all:v{_cacheVersion}";
        if (_cache.TryGetValue(key, out IReadOnlyList<FitnessClass>? cached) && cached is not null)
        {
            _logger.Log($"Cache HIT for {key}");
            return cached;
        }

        _logger.Log($"Cache MISS for {key}");
        var data = _inner.GetAll();
        _cache.Set(key, data, _cacheDuration);
        return data;
    }

    public IReadOnlyList<FitnessClass> Filter(Guid? trainerId, DateTime? date)
    {
        string key = $"classes:filter:v{_cacheVersion}:{trainerId?.ToString() ?? "any"}:{date?.ToString("yyyyMMdd") ?? "any"}";
        if (_cache.TryGetValue(key, out IReadOnlyList<FitnessClass>? cached) && cached is not null)
        {
            _logger.Log($"Cache HIT for {key}");
            return cached;
        }

        _logger.Log($"Cache MISS for {key}");
        var data = _inner.Filter(trainerId, date);
        _cache.Set(key, data, _cacheDuration);
        return data;
    }

    public FitnessClass? GetById(Guid id) => _inner.GetById(id);

    public IReadOnlyList<Trainer> GetAllTrainers() => _inner.GetAllTrainers();

    public ServiceResult<FitnessClass> Create(string title, Guid trainerId, DateTime startTime, DateTime endTime, int capacity)
    {
        var result = _inner.Create(title, trainerId, startTime, endTime, capacity);
        if (result.Success) InvalidateCache();
        return result;
    }

    public ServiceResult<FitnessClass> Update(Guid id, string title, Guid trainerId, DateTime startTime, DateTime endTime, int capacity)
    {
        var result = _inner.Update(id, title, trainerId, startTime, endTime, capacity);
        if (result.Success) InvalidateCache();
        return result;
    }

    public ServiceResult Delete(Guid id)
    {
        var result = _inner.Delete(id);
        if (result.Success) InvalidateCache();
        return result;
    }

    public void InvalidateCache()
    {
        Interlocked.Increment(ref _cacheVersion);
        _logger.Log($"Invalidated class query cache (version -> {_cacheVersion}).");
    }
}
