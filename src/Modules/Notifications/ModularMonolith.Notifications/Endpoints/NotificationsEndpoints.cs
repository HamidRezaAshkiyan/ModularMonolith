using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ModularMonolith.Notifications.Infrastructure;

namespace ModularMonolith.Notifications.Endpoints;

public static class NotificationsEndpoints
{
    public static void MapNotificationsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/notifications").WithTags("Notifications");

        group.MapGet("/", (INotificationStore store) =>
        {
            var notifications = store.GetAll();
            return Results.Ok(notifications);
        })
        .WithName("GetAllNotifications")
        .WithSummary("List all sent notifications across modules");

        group.MapGet("/order/{orderId:guid}", (Guid orderId, INotificationStore store) =>
        {
            var notifications = store.GetByOrderId(orderId);
            return Results.Ok(notifications);
        })
        .WithName("GetNotificationsByOrderId")
        .WithSummary("Get notifications triggered for a specific order");
    }
}
