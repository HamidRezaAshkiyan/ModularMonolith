using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModularMonolith.Catalog.Application;
using ModularMonolith.Catalog.Application.EventHandlers;
using ModularMonolith.Catalog.Contracts;
using ModularMonolith.Catalog.Domain;
using ModularMonolith.Catalog.Endpoints;
using ModularMonolith.Catalog.Infrastructure;
using ModularMonolith.Payments.Contracts.Events;
using ModularMonolith.Shared.Infrastructure.Modules;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Catalog;

public class CatalogModule : IModule
{
    public string Name => "Catalog";

    public void RegisterModule(IServiceCollection services, IConfiguration configuration)
    {
        // Internal persistence
        var connectionString = configuration.GetConnectionString("CatalogDb") 
                               ?? "Data Source=catalog.db";
        services.AddDbContext<CatalogDbContext>(options =>
            options.UseSqlite(connectionString));

        // Public contract interface implementation for synchronous cross-module queries
        services.AddScoped<ICatalogModule, CatalogModuleApi>();

        // Event handler registrations
        services.AddScoped<IIntegrationEventHandler<PaymentCompletedIntegrationEvent>, PaymentCompletedEventHandler>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapCatalogEndpoints();

        // Ensure database created & seed sample catalog items for easy out-of-the-box learning
        using var scope = endpoints.ServiceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
        db.Database.EnsureCreated();

        if (!db.Products.Any())
        {
            db.Products.AddRange(
                new Product(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Mechanical Keyboard", "RGB Mechanical Gaming Keyboard with tactile brown switches", 129.99m, 20),
                new Product(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Wireless Ergonomic Mouse", "Precision optical mouse with thumb wheel", 79.50m, 35),
                new Product(Guid.Parse("33333333-3333-3333-3333-333333333333"), "UltraWide 34\" Monitor", "144Hz curved QHD monitor with USB-C Hub", 499.00m, 10)
            );
            db.SaveChanges();
        }
    }
}
