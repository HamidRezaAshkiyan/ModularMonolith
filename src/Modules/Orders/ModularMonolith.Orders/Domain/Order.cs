using ModularMonolith.Shared.Kernel.Domain;

namespace ModularMonolith.Orders.Domain;

public class Order : AggregateRoot<Guid>
{
    private readonly List<OrderItem> _items = new();

    public string CustomerEmail { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    private Order() { }

    public Order(Guid id, string customerEmail, IEnumerable<OrderItem> items)
    {
        if (string.IsNullOrWhiteSpace(customerEmail))
            throw new ArgumentException("Customer email cannot be empty.", nameof(customerEmail));

        Id = id;
        CustomerEmail = customerEmail;
        Status = OrderStatus.PendingPayment;
        CreatedAtUtc = DateTime.UtcNow;

        foreach (var item in items)
        {
            _items.Add(item);
        }

        if (!_items.Any())
            throw new InvalidOperationException("An order must contain at least one item.");

        TotalAmount = _items.Sum(i => i.TotalPrice);
    }

    public void MarkAsPaid()
    {
        if (Status != OrderStatus.PendingPayment)
            throw new InvalidOperationException($"Cannot transition order '{Id}' from {Status} to {OrderStatus.Paid}.");

        Status = OrderStatus.Paid;
    }

    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Completed || Status == OrderStatus.Cancelled)
            throw new InvalidOperationException($"Cannot cancel order '{Id}' in status {Status}.");

        Status = OrderStatus.Cancelled;
        CancellationReason = reason;
    }
}
