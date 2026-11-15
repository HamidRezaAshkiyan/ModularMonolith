namespace ModularMonolith.Shared.Kernel.Events;

/// <summary>
/// Event bus interface for publishing integration events across modules in the monolith.
/// Decouples module publishers from module consumers.
/// </summary>
public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) 
        where TEvent : IIntegrationEvent;
}
