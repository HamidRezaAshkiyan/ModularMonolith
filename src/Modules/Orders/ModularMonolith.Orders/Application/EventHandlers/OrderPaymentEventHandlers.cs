using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ModularMonolith.Orders.Domain;
using ModularMonolith.Orders.Infrastructure;
using ModularMonolith.Payments.Contracts.Events;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Orders.Application.EventHandlers;

/// <summary>
/// Listens to PaymentCompletedIntegrationEvent from Payments module.
/// Decoupled interaction: Orders module marks order as Paid.
/// </summary>
public class PaymentCompletedEventHandler : IIntegrationEventHandler<PaymentCompletedIntegrationEvent>
{
    private readonly OrdersDbContext _dbContext;
    private readonly ILogger<PaymentCompletedEventHandler> _logger;

    public PaymentCompletedEventHandler(
        OrdersDbContext dbContext,
        ILogger<PaymentCompletedEventHandler> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task HandleAsync(PaymentCompletedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("💳 [Orders Module] Payment completed event received for Order: {OrderId} (Tx: {TxRef})",
            @event.OrderId, @event.TransactionReference);

        var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.Id == @event.OrderId, cancellationToken);
        if (order != null)
        {
            order.MarkAsPaid();
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("✅ [Orders Module] Order '{OrderId}' status updated to PAID.", order.Id);
        }
        else
        {
            _logger.LogWarning("⚠️ [Orders Module] Order '{OrderId}' not found for payment completed event.", @event.OrderId);
        }
    }
}

/// <summary>
/// Listens to PaymentFailedIntegrationEvent from Payments module.
/// Decoupled interaction: Orders module marks order as Cancelled.
/// </summary>
public class PaymentFailedEventHandler : IIntegrationEventHandler<PaymentFailedIntegrationEvent>
{
    private readonly OrdersDbContext _dbContext;
    private readonly ILogger<PaymentFailedEventHandler> _logger;

    public PaymentFailedEventHandler(
        OrdersDbContext dbContext,
        ILogger<PaymentFailedEventHandler> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task HandleAsync(PaymentFailedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("❌ [Orders Module] Payment failed event received for Order: {OrderId} (Reason: {Reason})",
            @event.OrderId, @event.FailureReason);

        var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.Id == @event.OrderId, cancellationToken);
        if (order != null)
        {
            order.Cancel($"Payment failed: {@event.FailureReason}");
            await _dbContext.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("🚫 [Orders Module] Order '{OrderId}' status updated to CANCELLED.", order.Id);
        }
    }
}
