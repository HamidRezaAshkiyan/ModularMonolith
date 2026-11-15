using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using ModularMonolith.Catalog.Contracts.DTOs;
using ModularMonolith.Catalog.Contracts.Events;
using ModularMonolith.Catalog.Domain;
using ModularMonolith.Catalog.Infrastructure;
using ModularMonolith.Shared.Kernel.Events;

namespace ModularMonolith.Catalog.Endpoints;

public record CreateProductRequest(string Name, string Description, decimal Price, int InitialStock);
public record RestockProductRequest(int Quantity);

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/catalog").WithTags("Catalog");

        group.MapGet("/products", async (CatalogDbContext db) =>
        {
            var products = await db.Products
                .AsNoTracking()
                .Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Price, p.StockQuantity))
                .ToListAsync();

            return Results.Ok(products);
        })
        .WithName("GetCatalogProducts")
        .WithSummary("List all products in the catalog");

        group.MapGet("/products/{id:guid}", async (Guid id, CatalogDbContext db) =>
        {
            var product = await db.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product is null)
                return Results.NotFound(new { message = $"Product with id '{id}' was not found." });

            return Results.Ok(new ProductDto(product.Id, product.Name, product.Description, product.Price, product.StockQuantity));
        })
        .WithName("GetCatalogProductById")
        .WithSummary("Get product details by ID");

        group.MapPost("/products", async (CreateProductRequest request, CatalogDbContext db, IEventBus eventBus) =>
        {
            var product = new Product(Guid.NewGuid(), request.Name, request.Description, request.Price, request.InitialStock);
            db.Products.Add(product);
            await db.SaveChangesAsync();

            // Publish integration event
            await eventBus.PublishAsync(new ProductCreatedIntegrationEvent(
                product.Id,
                product.Name,
                product.Price,
                product.StockQuantity
            ));

            var dto = new ProductDto(product.Id, product.Name, product.Description, product.Price, product.StockQuantity);
            return Results.Created($"/api/catalog/products/{product.Id}", dto);
        })
        .WithName("CreateProduct")
        .WithSummary("Create a new product in the catalog");

        group.MapPost("/products/{id:guid}/restock", async (Guid id, RestockProductRequest request, CatalogDbContext db) =>
        {
            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product is null)
                return Results.NotFound(new { message = $"Product with id '{id}' was not found." });

            product.Restock(request.Quantity);
            await db.SaveChangesAsync();

            return Results.Ok(new ProductDto(product.Id, product.Name, product.Description, product.Price, product.StockQuantity));
        })
        .WithName("RestockProduct")
        .WithSummary("Restock an existing product");
    }
}
