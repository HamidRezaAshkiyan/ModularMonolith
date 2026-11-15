using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ModularMonolith.Catalog.Contracts.Events;
using ModularMonolith.Catalog.Infrastructure;
using ModularMonolith.Payments.Contracts.Events;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Catalog.Application.EventHandlers;

/// <summary>
/// Listens to PaymentCompletedIntegrationEvent from Payments module.
/// Decoupled interaction: Catalog module automatically updates inventory upon confirmed payment.
/// </summary>
public class PaymentCompletedEventHandler : IIntegrationEventHandler<PaymentCompletedIntegrationEvent>
{
    private readonly CatalogDbContext _dbContext;
    private readonly IEventBus _eventBus;
    private readonly ILogger<PaymentCompletedEventHandler> _logger;

    public PaymentCompletedEventHandler(
        CatalogDbContext dbContext,
        IEventBus eventBus,
        ILogger<PaymentCompletedEventHandler> logger)
    {
        _dbContext = dbContext;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task HandleAsync(PaymentCompletedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("📦 [Catalog Module] Processing inventory deduction for paid order: {OrderId}", @event.OrderId);

        foreach (var item in @event.PurchasedItems)
        {
            var product = await _dbContext.Products.FirstOrDefaultAsync(p => p.Id == item.ProductId, cancellationToken);
            if (product != null)
            {
                product.DeductStock(item.Quantity);
                _logger.LogInformation("📉 [Catalog Module] Deducted {Quantity} units for product '{ProductName}' (Remaining: {Remaining})",
                    item.Quantity, product.Name, product.StockQuantity);

                await _eventBus.PublishAsync(new ProductStockDeductedIntegrationEvent(
                    product.Id,
                    item.Quantity,
                    product.StockQuantity,
                    @event.OrderId
                ), cancellationToken);
            }
            else
            {
                _logger.LogWarning("⚠️ [Catalog Module] Product ID {ProductId} not found during stock deduction.", item.ProductId);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
