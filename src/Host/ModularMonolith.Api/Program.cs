using ModularMonolith.Api.Endpoints;
using ModularMonolith.Catalog;
using ModularMonolith.Notifications;
using ModularMonolith.Orders;
using ModularMonolith.Payments;
using ModularMonolith.Shared.Infrastructure.Modules;

var builder = WebApplication.CreateBuilder(args);

// Configure logging for clean event-flow visibility in terminal
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

// 1. Shared Infrastructure (EventBus, HistoryStore, etc.)
builder.Services.AddSharedInfrastructure();

// 2. Register Independent Modules
// Notice how each module manages its own services, DbContext, and event listeners!
builder.Services.AddModule<CatalogModule>(builder.Configuration);
builder.Services.AddModule<OrdersModule>(builder.Configuration);
builder.Services.AddModule<PaymentsModule>(builder.Configuration);
builder.Services.AddModule<NotificationsModule>(builder.Configuration);

var app = builder.Build();

// 3. Map Module Endpoints and Audit Routes
app.MapModuleEndpoints();
app.MapEventAuditEndpoints();

// Welcome / System Info Route
app.MapGet("/", () => Results.Ok(new
{
    Application = "Modular Monolith Backend",
    Architecture = "Clean Architecture + Event-Driven Modular Monolith",
    Modules = new[]
    {
        new { Name = "Catalog", Description = "Manages products and inventory stock", Endpoints = "/api/catalog/products" },
        new { Name = "Orders", Description = "Order placement and status management", Endpoints = "/api/orders" },
        new { Name = "Payments", Description = "Payment processing and transaction simulation", Endpoints = "/api/payments" },
        new { Name = "Notifications", Description = "Cross-cutting notifications triggered by integration events", Endpoints = "/api/notifications" }
    },
    Audit = new
    {
        EventHistory = "/api/events/history"
    },
    Documentation = "See README.md for complete architecture overview, interaction flows, and test curl commands."
}));

app.Run();
