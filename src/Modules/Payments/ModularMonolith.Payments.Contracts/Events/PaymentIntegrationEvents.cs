using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Payments.Contracts.Events;

public record OrderItemPurchased(Guid ProductId, int Quantity, decimal UnitPrice);

public record PaymentCompletedIntegrationEvent(
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    IReadOnlyList<OrderItemPurchased> PurchasedItems,
    string TransactionReference
) : IntegrationEvent;

public record PaymentFailedIntegrationEvent(
    Guid PaymentId,
    Guid OrderId,
    decimal Amount,
    string FailureReason
) : IntegrationEvent;
