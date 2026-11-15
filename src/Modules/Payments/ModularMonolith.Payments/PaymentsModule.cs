using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModularMonolith.Orders.Contracts.Events;
using ModularMonolith.Payments.Application.EventHandlers;
using ModularMonolith.Payments.Application.Queries;
using ModularMonolith.Payments.Endpoints;
using ModularMonolith.Payments.Infrastructure;
using ModularMonolith.Shared.Infrastructure.Modules;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Payments;

public class PaymentsModule : IModule
{
    public string Name => "Payments";

    public void RegisterModule(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PaymentsDb") 
                               ?? "Data Source=payments.db";
        services.AddDbContext<PaymentsDbContext>(options =>
            options.UseSqlite(connectionString));

        services.AddScoped<GetPaymentsQueries>();

        // Register integration event handlers
        services.AddScoped<IIntegrationEventHandler<OrderPlacedIntegrationEvent>, OrderPlacedEventHandler>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPaymentsEndpoints();

        using var scope = endpoints.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        db.Database.EnsureCreated();
    }
}
