using Microsoft.Extensions.Logging;
using ModularMonolith.Notifications.Infrastructure;
using ModularMonolith.Orders.Contracts.Events;
using ModularMonolith.Payments.Contracts.Events;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Notifications.Application.EventHandlers;

/// <summary>
/// Listens to OrderPlacedIntegrationEvent to send order confirmation email.
/// </summary>
public class OrderPlacedNotificationHandler : IIntegrationEventHandler<OrderPlacedIntegrationEvent>
{
    private readonly INotificationStore _store;
    private readonly ILogger<OrderPlacedNotificationHandler> _logger;

    public OrderPlacedNotificationHandler(
        INotificationStore store,
        ILogger<OrderPlacedNotificationHandler> logger)
    {
        _store = store;
        _logger = logger;
    }

    public Task HandleAsync(OrderPlacedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var item = new NotificationItem(
            Guid.NewGuid(),
            @event.CustomerEmail,
            $"Order Confirmed: {@event.OrderId}",
            $"Thank you for your order! Total amount: {@event.TotalAmount:C}. We are currently processing your payment.",
            nameof(OrderPlacedIntegrationEvent),
            @event.OrderId,
            DateTime.UtcNow
        );

        _store.AddNotification(item);
        _logger.LogInformation("📧 [Notifications Module] Sent Order Confirmation to '{Recipient}' for Order {OrderId}",
            item.Recipient, item.AssociatedOrderId);

        return Task.CompletedTask;
    }
}

/// <summary>
/// Listens to PaymentCompletedIntegrationEvent to send receipt email.
/// </summary>
public class PaymentCompletedNotificationHandler : IIntegrationEventHandler<PaymentCompletedIntegrationEvent>
{
    private readonly INotificationStore _store;
    private readonly ILogger<PaymentCompletedNotificationHandler> _logger;

    public PaymentCompletedNotificationHandler(
        INotificationStore store,
        ILogger<PaymentCompletedNotificationHandler> logger)
    {
        _store = store;
        _logger = logger;
    }

    public Task HandleAsync(PaymentCompletedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var item = new NotificationItem(
            Guid.NewGuid(),
            "customer@example.com", // In real system, looked up or passed in event
            $"Payment Receipt for Order: {@event.OrderId}",
            $"Your payment of {@event.Amount:C} was successfully processed (Ref: {@event.TransactionReference}). Your order is now ready for fulfillment!",
            nameof(PaymentCompletedIntegrationEvent),
            @event.OrderId,
            DateTime.UtcNow
        );

        _store.AddNotification(item);
        _logger.LogInformation("📧 [Notifications Module] Sent Payment Receipt for Order {OrderId} (Tx: {TxRef})",
            item.AssociatedOrderId, @event.TransactionReference);

        return Task.CompletedTask;
    }
}

/// <summary>
/// Listens to PaymentFailedIntegrationEvent to alert customer.
/// </summary>
public class PaymentFailedNotificationHandler : IIntegrationEventHandler<PaymentFailedIntegrationEvent>
{
    private readonly INotificationStore _store;
    private readonly ILogger<PaymentFailedNotificationHandler> _logger;

    public PaymentFailedNotificationHandler(
        INotificationStore store,
        ILogger<PaymentFailedNotificationHandler> logger)
    {
        _store = store;
        _logger = logger;
    }

    public Task HandleAsync(PaymentFailedIntegrationEvent @event, CancellationToken cancellationToken = default)
    {
        var item = new NotificationItem(
            Guid.NewGuid(),
            "customer@example.com",
            $"Payment Failed for Order: {@event.OrderId}",
            $"We could not process your payment of {@event.Amount:C}. Reason: {@event.FailureReason}. Please retry with an alternative payment method.",
            nameof(PaymentFailedIntegrationEvent),
            @event.OrderId,
            DateTime.UtcNow
        );

        _store.AddNotification(item);
        _logger.LogWarning("📧 [Notifications Module] Sent Payment Failed Alert for Order {OrderId}",
            item.AssociatedOrderId);

        return Task.CompletedTask;
    }
}
