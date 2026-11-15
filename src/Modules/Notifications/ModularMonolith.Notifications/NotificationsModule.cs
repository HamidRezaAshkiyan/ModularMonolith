using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModularMonolith.Notifications.Application.EventHandlers;
using ModularMonolith.Notifications.Endpoints;
using ModularMonolith.Notifications.Infrastructure;
using ModularMonolith.Orders.Contracts.Events;
using ModularMonolith.Payments.Contracts.Events;
using ModularMonolith.Shared.Infrastructure.Modules;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Notifications;

public class NotificationsModule : IModule
{
    public string Name => "Notifications";

    public void RegisterModule(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<INotificationStore, InMemoryNotificationStore>();

        // Register handlers for events published by other modules
        services.AddScoped<IIntegrationEventHandler<OrderPlacedIntegrationEvent>, OrderPlacedNotificationHandler>();
        services.AddScoped<IIntegrationEventHandler<PaymentCompletedIntegrationEvent>, PaymentCompletedNotificationHandler>();
        services.AddScoped<IIntegrationEventHandler<PaymentFailedIntegrationEvent>, PaymentFailedNotificationHandler>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapNotificationsEndpoints();
    }
}
