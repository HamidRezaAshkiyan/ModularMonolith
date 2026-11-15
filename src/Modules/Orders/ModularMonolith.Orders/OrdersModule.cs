using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModularMonolith.Orders.Application.Commands;
using ModularMonolith.Orders.Application.EventHandlers;
using ModularMonolith.Orders.Application.Queries;
using ModularMonolith.Orders.Endpoints;
using ModularMonolith.Orders.Infrastructure;
using ModularMonolith.Payments.Contracts.Events;
using ModularMonolith.Shared.Infrastructure.Modules;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Orders;

public class OrdersModule : IModule
{
    public string Name => "Orders";

    public void RegisterModule(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("OrdersDb") 
                               ?? "Data Source=orders.db";
        services.AddDbContext<OrdersDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<PlaceOrderCommandHandler>();
        services.AddScoped<GetOrderQueries>();

        // Integration event handlers
        services.AddScoped<IIntegrationEventHandler<PaymentCompletedIntegrationEvent>, PaymentCompletedEventHandler>();
        services.AddScoped<IIntegrationEventHandler<PaymentFailedIntegrationEvent>, PaymentFailedEventHandler>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapOrdersEndpoints();

        using var scope = endpoints.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        db.Database.EnsureCreated();
    }
}
