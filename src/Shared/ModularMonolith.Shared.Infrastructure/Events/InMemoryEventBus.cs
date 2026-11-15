using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Shared.Infrastructure.Events;

/// <summary>
/// In-memory implementation of IEventBus for Modular Monolith architecture.
/// Resolves integration event handlers across registered modules and executes them.
/// In a distributed microservices setup, this could be replaced with RabbitMQ, Azure Service Bus, or Kafka.
/// </summary>
public class InMemoryEventBus : IEventBus
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<InMemoryEventBus> _logger;
    private readonly IEventHistoryStore _eventHistoryStore;

    public InMemoryEventBus(
        IServiceProvider serviceProvider,
        ILogger<InMemoryEventBus> logger,
        IEventHistoryStore eventHistoryStore)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _eventHistoryStore = eventHistoryStore;
    }

    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) 
        where TEvent : IIntegrationEvent
    {
        var eventType = @event.GetType();
        var handlerType = typeof(IIntegrationEventHandler<>).MakeGenericType(eventType);

        _logger.LogInformation("📢 [EventBus] Publishing integration event: {EventType} (ID: {EventId})", 
            @event.EventType, @event.EventId);

        using var scope = _serviceProvider.CreateScope();
        var handlers = scope.ServiceProvider.GetServices(handlerType).ToList();

        var handlersExecuted = new List<string>();

        if (!handlers.Any())
        {
            _logger.LogWarning("⚠️ [EventBus] No handlers registered for event: {EventType}", @event.EventType);
        }

        foreach (var handler in handlers)
        {
            if (handler == null) continue;

            var handlerName = handler.GetType().FullName ?? handler.GetType().Name;
            handlersExecuted.Add(handlerName);

            try
            {
                _logger.LogInformation("⚡ [EventBus] Executing handler: {HandlerName} for event {EventType}", 
                    handlerName, @event.EventType);

                var method = handlerType.GetMethod(nameof(IIntegrationEventHandler<TEvent>.HandleAsync));
                if (method != null)
                {
                    var task = (Task?)method.Invoke(handler, new object[] { @event, cancellationToken });
                    if (task != null)
                    {
                        await task;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ [EventBus] Error executing handler {HandlerName} for event {EventType}", 
                    handlerName, @event.EventType);
                throw;
            }
        }

        string payloadJson;
        try
        {
            payloadJson = JsonSerializer.Serialize((object)@event, new JsonSerializerOptions { WriteIndented = true });
        }
        catch
        {
            payloadJson = @event.ToString() ?? "{}";
        }

        _eventHistoryStore.AddEntry(new EventLogEntry(
            @event.EventId,
            @event.EventType,
            payloadJson,
            @event.OccurredOnUtc,
            handlersExecuted
        ));
    }
}
