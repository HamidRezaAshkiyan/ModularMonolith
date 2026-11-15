using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Orders.Contracts.Events;

public record OrderItemPlaced(
    Guid ProductId,
    string ProductName,
    int Quantity,
    decimal UnitPrice
);

public record OrderPlacedIntegrationEvent(
    Guid OrderId,
    string CustomerEmail,
    decimal TotalAmount,
    IReadOnlyList<OrderItemPlaced> Items
) : IntegrationEvent;

public record OrderStatusChangedIntegrationEvent(
    Guid OrderId,
    string PreviousStatus,
    string NewStatus
) : IntegrationEvent;
