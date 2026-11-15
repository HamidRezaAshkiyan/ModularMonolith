using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using ModularMonolith.Shared.Infrastructure.Events;

namespace ModularMonolith.Api.Endpoints;

public static class EventAuditEndpoints
{
    public static void MapEventAuditEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/events").WithTags("Event Audit");

        group.MapGet("/history", (IEventHistoryStore historyStore, int count = 50) =>
        {
            var entries = historyStore.GetRecentEntries(count);
            return Results.Ok(new
            {
                totalEntries = entries.Count,
                description = "Chronological log of cross-module integration events dispatched via the in-process EventBus.",
                events = entries
            });
        })
        .WithName("GetEventHistory")
        .WithSummary("Inspect real-time cross-module integration event history");
    }
}
