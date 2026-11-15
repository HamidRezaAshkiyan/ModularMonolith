namespace ModularMonolith.Notifications.Infrastructure;

public record NotificationItem(
    Guid Id,
    string Recipient,
    string Subject,
    string Message,
    string TriggeredByEvent,
    Guid AssociatedOrderId,
    DateTime SentAtUtc
);

public interface INotificationStore
{
    void AddNotification(NotificationItem notification);
    IReadOnlyList<NotificationItem> GetAll();
    IReadOnlyList<NotificationItem> GetByOrderId(Guid orderId);
}

public class InMemoryNotificationStore : INotificationStore
{
    private readonly List<NotificationItem> _notifications = new();
    private readonly object _lock = new();

    public void AddNotification(NotificationItem notification)
    {
        lock (_lock)
        {
            _notifications.Insert(0, notification);
        }
    }

    public IReadOnlyList<NotificationItem> GetAll()
    {
        lock (_lock)
        {
            return _notifications.ToList();
        }
    }

    public IReadOnlyList<NotificationItem> GetByOrderId(Guid orderId)
    {
        lock (_lock)
        {
            return _notifications.Where(n => n.AssociatedOrderId == orderId).ToList();
        }
    }
}
