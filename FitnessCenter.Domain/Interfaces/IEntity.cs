namespace FitnessCenter.Domain.Interfaces;

public interface IEntity
{
    Guid Id { get; }
}

public interface INotifiable
{
    string DisplayName { get; }
    string Email { get; }
    string PhoneNumber { get; }
}
