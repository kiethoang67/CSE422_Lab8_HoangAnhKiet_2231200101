using FitnessCenter.Domain.Interfaces;

namespace FitnessCenter.Domain.Entities;

public enum PaymentStatus
{
    Pending = 1,
    Completed = 2,
    Failed = 3
}

public class Payment : IEntity
{
    public Guid Id { get; private set; }
    public Guid MemberId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    public string PaymentMethod { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string? FailureReason { get; private set; }

    public Payment(Guid id, Guid memberId, decimal amount, string paymentMethod = "Card", string currency = "VND")
    {
        if (memberId == Guid.Empty) throw new ArgumentException("MemberId is required.", nameof(memberId));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be positive.");

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        MemberId = memberId;
        Amount = amount;
        PaymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? "Card" : paymentMethod.Trim();
        Currency = string.IsNullOrWhiteSpace(currency) ? "VND" : currency.Trim().ToUpperInvariant();
        CreatedAt = DateTime.UtcNow;
        Status = PaymentStatus.Pending;
    }

    public void MarkCompleted()
    {
        Status = PaymentStatus.Completed;
        FailureReason = null;
    }

    public void MarkFailed(string reason)
    {
        Status = PaymentStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Unknown payment error." : reason.Trim();
    }
}
