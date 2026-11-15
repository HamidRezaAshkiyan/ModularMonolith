using Microsoft.Extensions.Logging;
using ModularMonolith.Orders.Contracts.Events;
using ModularMonolith.Payments.Contracts.Events;
using ModularMonolith.Payments.Domain;
using ModularMonolith.Payments.Infrastructure;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Payments.Application.EventHandlers;

/// <summary>
/// Listens to OrderPlacedIntegrationEvent from Orders module.
/// Decoupled interaction: Payments module processes payment automatically when an order is placed.
/// </summary>
public class OrderPlacedEventHandler : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
{
    private readonly PaymentsDbContext _dbContext;
    private readonly IEventBus _eventBus;
    private readonly ILogger<OrderPlacedEventHandler> _logger;

    public OrderPlacedEventHandler(
        PaymentsDbContext dbContext,
        IEventBus eventBus,
        ILogger<OrderPlacedEventHandler> logger)
    {
        _dbContext = dbContext;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task HandleAsync(OrderPlacedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("💳 [Payments Module] Received OrderPlacedIntegrationEvent for Order: {OrderId}, Amount: {Amount:C}",
            @event.OrderId, @event.TotalAmount);

        var payment = new Payment(Guid.NewGuid(), @event.OrderId, @event.TotalAmount);
        _dbContext.Payments.Add(payment);

        // Simulation logic: Amounts >= 5000 fail to demonstrate negative event flow
        bool isPaymentApproved = @event.TotalAmount < 5000m;

        if (isPaymentApproved)
        {
            var txRef = $"TXN-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            payment.Complete(txRef);
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("✅ [Payments Module] Payment approved. Tx: {TxRef}. Publishing PaymentCompletedIntegrationEvent...", txRef);

            var purchasedItems = @event.Items
                .Select(i => new OrderItemPurchased(i.ProductId, i.Quantity, i.UnitPrice))
                .ToList();

            // Publish integration event to announce payment completion
            await _eventBus.PublishAsync(new PaymentCompletedIntegrationEvent(
                payment.Id,
                payment.OrderId,
                payment.Amount,
                purchasedItems,
                txRef
            ), cancellationToken);
        }
        else
        {
            var reason = "Transaction exceeds maximum automated checkout limit ($5,000.00).";
            payment.Fail(reason);
            await _dbContext.SaveChangesAsync(cancellationToken);

            _logger.LogWarning("❌ [Payments Module] Payment rejected. Reason: {Reason}. Publishing PaymentFailedIntegrationEvent...", reason);

            // Publish integration event to announce payment failure
            await _eventBus.PublishAsync(new PaymentFailedIntegrationEvent(
                payment.Id,
                payment.OrderId,
                payment.Amount,
                reason
            ), cancellationToken);
        }
    }
}
