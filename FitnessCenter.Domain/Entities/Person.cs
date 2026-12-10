using FitnessCenter.Domain.Interfaces;

namespace FitnessCenter.Domain.Entities;

public abstract class Person : IEntity, INotifiable
{
    public Guid Id { get; protected set; }

    private string _fullName = string.Empty;
    public string FullName
    {
        get => _fullName;
        protected set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Full name cannot be empty.", nameof(FullName));
            }
            _fullName = value.Trim();
        }
    }

    private string _email = string.Empty;
    public string Email
    {
        get => _email;
        protected set
        {
            if (string.IsNullOrWhiteSpace(value) || !value.Contains('@'))
            {
                throw new ArgumentException("A valid email address is required.", nameof(Email));
            }
            _email = value.Trim();
        }
    }

    private string _phoneNumber = string.Empty;
    public string PhoneNumber
    {
        get => _phoneNumber;
        protected set
        {
            if (string.IsNullOrWhiteSpace(value) || value.Trim().Length < 8)
            {
                throw new ArgumentException("Phone number must be at least 8 characters.", nameof(PhoneNumber));
            }
            _phoneNumber = value.Trim();
        }
    }

    public string DisplayName => FullName;

    protected Person(Guid id, string fullName, string email, string phoneNumber)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        FullName = fullName;
        Email = email;
        PhoneNumber = phoneNumber;
    }

    public abstract string GetRoleSummary();
}
