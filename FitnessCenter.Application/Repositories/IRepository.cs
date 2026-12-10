using System.Collections.Concurrent;
using FitnessCenter.Domain.Interfaces;

namespace FitnessCenter.Application.Repositories;

/// <summary>
/// Part 4: Generic repository with a generic constraint (where T : class, IEntity).
/// Eliminates CRUD duplication across Member, FitnessClass, Trainer, Booking, and Payment.
/// </summary>
public interface IRepository<T> where T : class, IEntity
{
    T? GetById(Guid id);
    IReadOnlyList<T> GetAll();
    IReadOnlyList<T> Find(Func<T, bool> predicate);
    void Add(T entity);
    void Update(T entity);
    bool Delete(Guid id);
}

public sealed class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
{
    private readonly ConcurrentDictionary<Guid, T> _storage = new();

    public T? GetById(Guid id) => _storage.TryGetValue(id, out var entity) ? entity : null;

    public IReadOnlyList<T> GetAll() => _storage.Values.ToList().AsReadOnly();

    public IReadOnlyList<T> Find(Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _storage.Values.Where(predicate).ToList().AsReadOnly();
    }

    public void Add(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (!_storage.TryAdd(entity.Id, entity))
        {
            throw new InvalidOperationException($"{typeof(T).Name} with Id '{entity.Id}' already exists.");
        }
    }

    public void Update(T entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (!_storage.ContainsKey(entity.Id))
        {
            throw new KeyNotFoundException($"{typeof(T).Name} with Id '{entity.Id}' was not found.");
        }
        _storage[entity.Id] = entity;
    }

    public bool Delete(Guid id) => _storage.TryRemove(id, out _);
}
