namespace ModularMonolith.Shared.Kernel.Events;

/// <summary>
/// Represents an event that crosses module boundaries.
/// Unlike domain events which are internal to an aggregate/module,
/// integration events are part of the module's public contract.
/// </summary>
public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTime OccurredOnUtc { get; }
    string EventType => GetType().Name;
}

public abstract record IntegrationEvent : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
}
