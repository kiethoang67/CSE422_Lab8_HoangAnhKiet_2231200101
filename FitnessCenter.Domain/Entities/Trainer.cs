namespace FitnessCenter.Domain.Entities;

public class Trainer : Person
{
    private string _specialty = string.Empty;
    public string Specialty
    {
        get => _specialty;
        private set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Trainer specialty cannot be empty.", nameof(Specialty));
            }
            _specialty = value.Trim();
        }
    }

    public string CertificationCode { get; private set; }

    public Trainer(
        Guid id,
        string fullName,
        string email,
        string phoneNumber,
        string specialty,
        string certificationCode = "CERT-001")
        : base(id, fullName, email, phoneNumber)
    {
        Specialty = specialty;
        CertificationCode = string.IsNullOrWhiteSpace(certificationCode) ? "CERT-001" : certificationCode.Trim();
    }

    public override string GetRoleSummary() => $"Trainer {FullName} ({Specialty})";
}
