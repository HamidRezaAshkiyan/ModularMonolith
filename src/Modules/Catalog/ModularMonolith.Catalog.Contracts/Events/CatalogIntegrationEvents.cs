using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Catalog.Contracts.Events;

public record ProductCreatedIntegrationEvent(
    Guid ProductId,
    string Name,
    decimal Price,
    int InitialStock
) : IntegrationEvent;

public record ProductStockDeductedIntegrationEvent(
    Guid ProductId,
    int QuantityDeducted,
    int RemainingStock,
    Guid AssociatedOrderId
) : IntegrationEvent;
