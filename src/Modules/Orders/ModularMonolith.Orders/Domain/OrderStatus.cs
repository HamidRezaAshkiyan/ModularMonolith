namespace ModularMonolith.Orders.Domain;

public enum OrderStatus
{
    PendingPayment = 1,
    Paid = 2,
    Cancelled = 3,
    Completed = 4
}
