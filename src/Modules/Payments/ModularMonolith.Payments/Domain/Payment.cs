using ModularMonolith.Shared.Kernel.Domain;

namespace ModularMonolith.Payments.Domain;

public enum PaymentStatus
{
    Pending = 1,
    Completed = 2,
    Failed = 3
}

public class Payment : AggregateRoot<Guid>
{
    public Guid OrderId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string? TransactionReference { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private Payment() { }

    public Payment(Guid id, Guid orderId, decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be greater than zero.");

        Id = id;
        OrderId = orderId;
        Amount = amount;
        Status = PaymentStatus.Pending;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public void Complete(string transactionReference)
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException($"Cannot complete payment '{Id}' from status {Status}.");

        Status = PaymentStatus.Completed;
        TransactionReference = transactionReference;
    }

    public void Fail(string reason)
    {
        if (Status != PaymentStatus.Pending)
            throw new InvalidOperationException($"Cannot fail payment '{Id}' from status {Status}.");

        Status = PaymentStatus.Failed;
        FailureReason = reason;
    }
}
