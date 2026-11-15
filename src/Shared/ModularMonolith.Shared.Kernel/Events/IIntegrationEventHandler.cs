namespace ModularMonolith.Shared.Kernel.Events;

/// <summary>
/// Handler for cross-module integration events.
/// Implemented by modules that wish to react to other modules' events.
/// </summary>
public interface IIntegrationEventHandler<in TEvent> where TEvent : IIntegrationEvent
{
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken = default);
}
