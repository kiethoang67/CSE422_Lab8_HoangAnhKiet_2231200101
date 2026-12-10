using FitnessCenter.Application.Patterns;
using FitnessCenter.Application.Repositories;
using FitnessCenter.Domain.Entities;
using FitnessCenter.Domain.ValueObjects;

namespace FitnessCenter.Application.Services;

public interface IFitnessClassService
{
    IReadOnlyList<FitnessClass> GetAll();
    IReadOnlyList<FitnessClass> Filter(Guid? trainerId, DateTime? date);
    FitnessClass? GetById(Guid id);
    ServiceResult<FitnessClass> Create(string title, Guid trainerId, DateTime startTime, DateTime endTime, int capacity);
    ServiceResult<FitnessClass> Update(Guid id, string title, Guid trainerId, DateTime startTime, DateTime endTime, int capacity);
    ServiceResult Delete(Guid id);
    IReadOnlyList<Trainer> GetAllTrainers();
}

public sealed class FitnessClassService : IFitnessClassService
{
    private readonly IRepository<FitnessClass> _classRepository;
    private readonly IRepository<Trainer> _trainerRepository;
    private readonly IRepository<Member> _memberRepository;
    private readonly IClassNotificationSubject _notificationSubject;
    private readonly IFitnessLogger _logger;

    public FitnessClassService(
        IRepository<FitnessClass> classRepository,
        IRepository<Trainer> trainerRepository,
        IRepository<Member> memberRepository,
        IClassNotificationSubject notificationSubject,
        IFitnessLogger logger)
    {
        _classRepository = classRepository;
        _trainerRepository = trainerRepository;
        _memberRepository = memberRepository;
        _notificationSubject = notificationSubject;
        _logger = logger;
    }

    public IReadOnlyList<FitnessClass> GetAll() =>
        _classRepository.GetAll()
            .OrderBy(c => c.Schedule.StartTime)
            .ToList()
            .AsReadOnly();

    public IReadOnlyList<FitnessClass> Filter(Guid? trainerId, DateTime? date)
    {
        return _classRepository.Find(c =>
                (!trainerId.HasValue || c.TrainerId == trainerId.Value) &&
                (!date.HasValue || c.Schedule.StartTime.Date == date.Value.Date))
            .OrderBy(c => c.Schedule.StartTime)
            .ToList()
            .AsReadOnly();
    }

    public FitnessClass? GetById(Guid id) => _classRepository.GetById(id);

    public IReadOnlyList<Trainer> GetAllTrainers() =>
        _trainerRepository.GetAll().OrderBy(t => t.FullName).ToList().AsReadOnly();

    public ServiceResult<FitnessClass> Create(string title, Guid trainerId, DateTime startTime, DateTime endTime, int capacity)
    {
        var trainer = _trainerRepository.GetById(trainerId);
        if (trainer is null)
        {
            return ServiceResult<FitnessClass>.Fail("Selected trainer does not exist.");
        }

        try
        {
            var slot = new ScheduleSlot(startTime, endTime);
            var fitnessClass = new FitnessClass(Guid.NewGuid(), title, trainer.Id, trainer.FullName, slot, capacity);
            _classRepository.Add(fitnessClass);
            _logger.Log($"Created class '{fitnessClass.Title}' at {startTime:yyyy-MM-dd HH:mm}.");
            return ServiceResult<FitnessClass>.Ok(fitnessClass, "Fitness class created successfully.");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ServiceResult<FitnessClass>.Fail(ex.Message);
        }
    }

    public ServiceResult<FitnessClass> Update(Guid id, string title, Guid trainerId, DateTime startTime, DateTime endTime, int capacity)
    {
        var existing = _classRepository.GetById(id);
        if (existing is null)
        {
            return ServiceResult<FitnessClass>.Fail("Fitness class not found.");
        }

        var trainer = _trainerRepository.GetById(trainerId);
        if (trainer is null)
        {
            return ServiceResult<FitnessClass>.Fail("Selected trainer does not exist.");
        }

        EventHandler<Domain.Events.ClassChangedEventArgs>? handler = null;
        handler = (_, args) =>
        {
            var members = args.AffectedMemberIds
                .Select(mid => _memberRepository.GetById(mid))
                .Where(m => m is not null)
                .Cast<Member>();
            _notificationSubject.NotifyAll(members, $"Class Updated: {args.ClassTitle}", args.ChangeDescription);
        };

        existing.ClassChanged += handler;
        try
        {
            var slot = new ScheduleSlot(startTime, endTime);
            existing.UpdateDetails(title, trainer.Id, trainer.FullName, slot, capacity);
            _classRepository.Update(existing);
            _logger.Log($"Updated class '{existing.Title}'.");
            return ServiceResult<FitnessClass>.Ok(existing, "Fitness class updated successfully.");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ServiceResult<FitnessClass>.Fail(ex.Message);
        }
        finally
        {
            existing.ClassChanged -= handler;
        }
    }

    public ServiceResult Delete(Guid id)
    {
        var existing = _classRepository.GetById(id);
        if (existing is null)
        {
            return ServiceResult.Fail("Fitness class not found.");
        }

        if (existing.BookedMemberIds.Count > 0 && !existing.IsCancelled)
        {
            return ServiceResult.Fail("Cancel the class before deleting it because members are currently booked.");
        }

        _classRepository.Delete(id);
        _logger.Log($"Deleted class '{existing.Title}'.");
        return ServiceResult.Ok("Fitness class deleted successfully.");
    }
}
